using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Publisher.Interfaces;
using Publisher.Models;
using Spectre.Console;
using System.ComponentModel.DataAnnotations;
using ValidationResult = System.ComponentModel.DataAnnotations.ValidationResult;

namespace Publisher.Services;

public class PublisherService(
    ILogger<PublisherService> logger,
    IOptions<PublisherSettings> settings,
    IEnumerable<IStepExecutor> steps,
    IUserInteractionService userInteractionService) : IPublisherService
{
    private readonly PublisherSettings _settings = settings.Value;
    private readonly IEnumerable<IStepExecutor> _steps = steps.OrderBy(s => s.Order);

    public async Task<bool> ExecuteAsync(PublisherOptions options, CancellationToken cancellationToken = default)
    {
        try
        {
            logger.LogInformation("=== Publisher Application Started ===");
            logger.LogInformation("Version: {Version}, Environment: {Environment}",
                GetType().Assembly.GetName().Version, _settings.Environment);

            // Merge options with settings
            var effectiveSettings = MergeSettings(options);

            // Validate settings
            var validationResults = ValidateSettings(effectiveSettings);
            if (validationResults.Any())
            {
                logger.LogError("Configuration validation failed:");
                foreach (var error in validationResults)
                {
                    logger.LogError("  - {ErrorMessage}", error.ErrorMessage);
                    AnsiConsole.MarkupLine($"[red]✗ {error.ErrorMessage}[/]");
                }
                return false;
            }

            // Display summary
            userInteractionService.DisplaySummary(options);

            // Execute steps
            foreach (var step in _steps)
            {
                AnsiConsole.MarkupLine($"[yellow]▶ Executing: {step.StepName}[/]");

                var success = await step.ExecuteAsync(effectiveSettings, cancellationToken);
                if (!success)
                {
                    AnsiConsole.MarkupLine($"[red]✗ {step.StepName} failed[/]");
                    logger.LogError("Step {StepName} failed, aborting execution", step.StepName);
                    return false;
                }

                AnsiConsole.MarkupLine($"[green]✓ {step.StepName} completed[/]");
            }

            AnsiConsole.MarkupLine("[green]🎉 Publisher execution completed successfully![/]");
            logger.LogInformation("=== Publisher Application Completed Successfully ===");
            return true;
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Publisher execution failed with unhandled exception");
            AnsiConsole.MarkupLine($"[red]💥 Publisher failed: {ex.Message}[/]");
            return false;
        }
    }

    private PublisherSettings MergeSettings(PublisherOptions options)
    {
        return new PublisherSettings
        {
            Environment = options.Environment ?? _settings.Environment,
            Configuration = options.Configuration ?? _settings.Configuration,
            Platform = options.Platform ?? _settings.Platform,
            OutputPath = options.OutputPath ?? _settings.OutputPath,
            ProjectPath = options.ProjectPath ?? _settings.ProjectPath,
            CleanList = _settings.CleanList
        };
    }

    private List<ValidationResult> ValidateSettings(PublisherSettings settings)
    {
        var validationResults = new List<ValidationResult>();
        var validationContext = new ValidationContext(settings);

        Validator.TryValidateObject(settings, validationContext, validationResults, true);

        // Additional custom validations
        if (!string.IsNullOrEmpty(settings.ProjectPath))
        {
            if (!File.Exists(settings.ProjectPath))
            {
                validationResults.Add(new ValidationResult($"Project file not found: {settings.ProjectPath}"));
            }
            else if (!settings.ProjectPath.EndsWith(".csproj", StringComparison.OrdinalIgnoreCase) &&
                     !settings.ProjectPath.EndsWith(".vbproj", StringComparison.OrdinalIgnoreCase) &&
                     !settings.ProjectPath.EndsWith(".fsproj", StringComparison.OrdinalIgnoreCase))
            {
                validationResults.Add(new ValidationResult($"Project file must be a .csproj, .vbproj, or .fsproj file: {settings.ProjectPath}"));
            }
        }

        // Validate output path is not the same as project directory
        if (!string.IsNullOrEmpty(settings.OutputPath) && !string.IsNullOrEmpty(settings.ProjectPath))
        {
            var projectDir = Path.GetDirectoryName(Path.GetFullPath(settings.ProjectPath));
            var outputDir = Path.GetFullPath(settings.OutputPath);

            if (string.Equals(projectDir, outputDir, StringComparison.OrdinalIgnoreCase))
            {
                validationResults.Add(new ValidationResult("Output path cannot be the same as the project directory"));
            }
        }

        // Validate platform format
        if (!string.IsNullOrEmpty(settings.Platform))
        {
            var validPlatforms = new[] { "win-x64", "win-x86", "win-arm64", "linux-x64", "linux-arm64", "linux-musl-x64", "osx-x64", "osx-arm64" };
            if (!validPlatforms.Contains(settings.Platform, StringComparer.OrdinalIgnoreCase))
            {
                logger.LogWarning("Platform '{Platform}' might not be a standard .NET runtime identifier", settings.Platform);
            }
        }

        return validationResults;
    }
}