using Deploy.Interfaces;
using Deploy.Models;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Spectre.Console;
using System.ComponentModel.DataAnnotations;

namespace Deploy.Services;

public class DeployerService : IDeployerService
{
    private readonly ILogger<DeployerService> _logger;
    private readonly DeployerSettings _settings;
    private readonly IEnumerable<IStepExecutor> _steps;
    private readonly IUserInteractionService _userInteractionService;
    private readonly IBackupService _backupService;

    public DeployerService(
        ILogger<DeployerService> logger,
        IOptions<DeployerSettings> settings,
        IEnumerable<IStepExecutor> steps,
        IUserInteractionService userInteractionService,
        IBackupService backupService)
    {
        _logger = logger;
        _settings = settings.Value;
        _steps = steps.OrderBy(s => s.Order);
        _userInteractionService = userInteractionService;
        _backupService = backupService;
    }

    public async Task<bool> ExecuteAsync(DeployerOptions options, CancellationToken cancellationToken = default)
    {
        try
        {
            _logger.LogInformation("=== Deployer Application Started ===");
            _logger.LogInformation("Version: {Version}, Timestamp: {Timestamp}",
                GetType().Assembly.GetName().Version, DateTime.Now);

            // Merge options with settings
            var effectiveSettings = MergeSettings(options);

            // Validate settings
            var validationResults = ValidateSettings(effectiveSettings);
            if (validationResults.Any())
            {
                _logger.LogError("Configuration validation failed:");
                foreach (var error in validationResults)
                {
                    _logger.LogError("  - {ErrorMessage}", error.ErrorMessage);
                    AnsiConsole.MarkupLine($"[red]✗ {error.ErrorMessage}[/]");
                }
                return false;
            }

            // Display summary
            _userInteractionService.DisplaySummary(options);

            BackupInfo? backupInfo = null;

            // Execute steps
            foreach (var step in _steps)
            {
                AnsiConsole.MarkupLine($"[yellow]▶ Executing: {step.StepName}[/]");

                bool success;
                if (step.StepName == "Create Backup")
                {
                    success = await step.ExecuteAsync(effectiveSettings, null, cancellationToken);
                    // Store backup info for potential restore
                    if (success && Directory.Exists(effectiveSettings.DestinationPath))
                    {
                        var backupName = _backupService.GenerateBackupName();
                        backupInfo = new BackupInfo
                        {
                            BackupName = backupName,
                            BackupPath = Path.Combine(effectiveSettings.BackupPath, backupName),
                            CreatedAt = DateTime.Now
                        };
                    }
                }
                else
                {
                    success = await step.ExecuteAsync(effectiveSettings, backupInfo, cancellationToken);
                }

                if (!success)
                {
                    AnsiConsole.MarkupLine($"[red]✗ {step.StepName} failed[/]");
                    _logger.LogError("Step {StepName} failed, aborting execution", step.StepName);
                    return false;
                }

                AnsiConsole.MarkupLine($"[green]✓ {step.StepName} completed[/]");
            }

            AnsiConsole.MarkupLine("[green]🚀 Deployment completed successfully![/]");
            _logger.LogInformation("=== Deployer Application Completed Successfully ===");
            return true;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Deployer execution failed with unhandled exception");
            AnsiConsole.MarkupLine($"[red]💥 Deployment failed: {ex.Message}[/]");
            return false;
        }
    }

    private DeployerSettings MergeSettings(DeployerOptions options)
    {
        return new DeployerSettings
        {
            SourcePath = options.SourcePath ?? _settings.SourcePath,
            DestinationPath = options.DestinationPath ?? _settings.DestinationPath,
            BackupPath = options.BackupPath ?? _settings.BackupPath,
            RestoreList = _settings.RestoreList,
            DefaultRetryCount = options.RetryCount > 0 ? options.RetryCount : _settings.DefaultRetryCount
        };
    }

    private static List<System.ComponentModel.DataAnnotations.ValidationResult> ValidateSettings(DeployerSettings settings)
    {
        var validationResults = new List<System.ComponentModel.DataAnnotations.ValidationResult>();
        var validationContext = new ValidationContext(settings);

        Validator.TryValidateObject(settings, validationContext, validationResults, true);

        // Additional custom validations
        if (!string.IsNullOrEmpty(settings.SourcePath) && !Directory.Exists(settings.SourcePath))
        {
            validationResults.Add(new System.ComponentModel.DataAnnotations.ValidationResult($"Source directory not found: {settings.SourcePath}"));
        }

        return validationResults;
    }
}