using Microsoft.Extensions.Logging;
using Publisher.Interfaces;
using Publisher.Models;
using System.Diagnostics;

namespace Publisher.Services.Steps;

public class PublishStep : IStepExecutor
{
    private readonly ILogger<PublishStep> _logger;
    private readonly IRetryService _retryService;

    public string StepName => "Publish Application";
    public int Order => 2;

    public PublishStep(ILogger<PublishStep> logger, IRetryService retryService)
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
                var arguments = $"publish \"{settings.ProjectPath}\" -c {settings.Configuration} -r {settings.Platform} -o \"{settings.OutputPath}\"";
                _logger.LogDebug("Executing: dotnet {Arguments}", arguments);

                var processStartInfo = new ProcessStartInfo
                {
                    FileName = "dotnet",
                    Arguments = arguments,
                    UseShellExecute = false,
                    RedirectStandardOutput = true,
                    RedirectStandardError = true,
                    CreateNoWindow = true
                };

                using var process = Process.Start(processStartInfo);
                if (process == null)
                {
                    throw new InvalidOperationException("Failed to start dotnet process");
                }

                var outputTask = process.StandardOutput.ReadToEndAsync(cancellationToken);
                var errorTask = process.StandardError.ReadToEndAsync(cancellationToken);

                await process.WaitForExitAsync(cancellationToken);

                var output = await outputTask;
                var error = await errorTask;

                _logger.LogDebug("dotnet publish output: {Output}", output);

                if (process.ExitCode != 0)
                {
                    _logger.LogError("dotnet publish failed with exit code {ExitCode}", process.ExitCode);
                    _logger.LogError("Error output: {Error}", error);
                    _logger.LogError("Standard output: {Output}", output);
                    throw new InvalidOperationException($"dotnet publish failed with exit code {process.ExitCode}. Error: {error}");
                }

                return true;
            }, 2, "dotnet publish", cancellationToken);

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