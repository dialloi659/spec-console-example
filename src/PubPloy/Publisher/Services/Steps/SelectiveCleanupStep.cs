using Microsoft.Extensions.Logging;
using Publisher.Interfaces;
using Publisher.Models;

namespace Publisher.Services.Steps;

public class SelectiveCleanupStep : IStepExecutor
{
    private readonly ILogger<SelectiveCleanupStep> _logger;

    public string StepName => "Selective Cleanup";
    public int Order => 4;

    public SelectiveCleanupStep(ILogger<SelectiveCleanupStep> logger)
    {
        _logger = logger;
    }

    public async Task<bool> ExecuteAsync(PublisherSettings settings, CancellationToken cancellationToken = default)
    {
        _logger.LogInformation("Starting {StepName}", StepName);

        try
        {
            if (settings.CleanList.Length == 0)
            {
                _logger.LogInformation("No cleanup items specified, skipping {StepName}", StepName);
                return true;
            }

            await Task.Run(() =>
            {
                var outputDirectory = new DirectoryInfo(settings.OutputPath);

                foreach (var cleanItem in settings.CleanList)
                {
                    _logger.LogDebug("Processing cleanup item: {CleanItem}", cleanItem);

                    // Handle wildcards for files
                    if (cleanItem.Contains('*'))
                    {
                        var files = outputDirectory.GetFiles(cleanItem, SearchOption.AllDirectories);
                        foreach (var file in files)
                        {
                            _logger.LogDebug("Deleting file: {FilePath}", file.FullName);
                            file.Delete();
                        }
                    }
                    else
                    {
                        var fullPath = Path.Combine(settings.OutputPath, cleanItem);

                        // Check if it's a directory
                        if (Directory.Exists(fullPath))
                        {
                            _logger.LogDebug("Deleting directory: {DirectoryPath}", fullPath);
                            Directory.Delete(fullPath, true);
                        }
                        // Check if it's a file
                        else if (File.Exists(fullPath))
                        {
                            _logger.LogDebug("Deleting file: {FilePath}", fullPath);
                            File.Delete(fullPath);
                        }
                        else
                        {
                            _logger.LogWarning("Cleanup item not found: {CleanItem}", fullPath);
                        }
                    }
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