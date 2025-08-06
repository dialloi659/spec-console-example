using Microsoft.Extensions.Logging;
using Publisher.Interfaces;
using Publisher.Models;

namespace Publisher.Services.Steps;

public class ConfigurationSwapStep : IStepExecutor
{
    private readonly ILogger<ConfigurationSwapStep> _logger;

    public string StepName => "Configuration Swap";
    public int Order => 3;

    public ConfigurationSwapStep(ILogger<ConfigurationSwapStep> logger)
    {
        _logger = logger;
    }

    public async Task<bool> ExecuteAsync(PublisherSettings settings, CancellationToken cancellationToken = default)
    {
        _logger.LogInformation("Starting {StepName}", StepName);

        try
        {
            await Task.Run(() =>
            {
                var outputDirectory = new DirectoryInfo(settings.OutputPath);
                var appSettingsFiles = outputDirectory.GetFiles("appsettings.*.json");

                // Delete all appsettings.*.json files
                foreach (var file in appSettingsFiles)
                {
                    _logger.LogDebug("Deleting {FileName}", file.Name);
                    file.Delete();
                }

                // Find and rename the environment-specific file
                var envConfigFile = Path.Combine(settings.OutputPath, $"appsettings.{settings.Environment}.json");
                var targetConfigFile = Path.Combine(settings.OutputPath, "appsettings.json");

                if (File.Exists(envConfigFile))
                {
                    _logger.LogDebug("Renaming {EnvFile} to appsettings.json", envConfigFile);

                    // Delete existing appsettings.json if it exists
                    if (File.Exists(targetConfigFile))
                    {
                        File.Delete(targetConfigFile);
                    }

                    File.Move(envConfigFile, targetConfigFile);
                }
                else
                {
                    _logger.LogWarning("Environment configuration file {EnvFile} not found", envConfigFile);
                }
            }, cancellationToken);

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