using Microsoft.Extensions.Logging;
using Publisher.Interfaces;
using Publisher.Models;

namespace Publisher.Services.Steps;

public class CleanOutputStep : IStepExecutor
{
    private readonly ILogger<CleanOutputStep> _logger;
    private readonly IRetryService _retryService;

    public string StepName => "Clean Output";
    public int Order => 1;

    public CleanOutputStep(ILogger<CleanOutputStep> logger, IRetryService retryService)
    {
        _logger = logger;
        _retryService = retryService;
    }

    public async Task<bool> ExecuteAsync(PublisherSettings settings, CancellationToken cancellationToken = default)
    {
        _logger.LogInformation("Starting {StepName}", StepName);

        try
        {
            await _retryService.ExecuteWithRetryAsync(async () =>
            {
                if (Directory.Exists(settings.OutputPath))
                {
                    _logger.LogDebug("Deleting contents of {OutputPath}", settings.OutputPath);

                    var directory = new DirectoryInfo(settings.OutputPath);
                    foreach (var file in directory.GetFiles())
                    {
                        file.Delete();
                    }
                    foreach (var dir in directory.GetDirectories())
                    {
                        dir.Delete(true);
                    }
                }
                else
                {
                    _logger.LogDebug("Creating output directory {OutputPath}", settings.OutputPath);
                    Directory.CreateDirectory(settings.OutputPath);
                }

                return true;
            }, 3, "Clean Output Directory", cancellationToken);

            _logger.LogInformation("{StepName} completed successfully", StepName);
            return true;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "{StepName} failed", StepName);
            return false;
        }
    }
}