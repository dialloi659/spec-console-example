using Deploy.Interfaces;
using Deploy.Models;
using Microsoft.Extensions.Logging;

namespace Deploy.Services.Steps;

public class BackupStep : IStepExecutor
{
    private readonly ILogger<BackupStep> _logger;
    private readonly IBackupService _backupService;
    private readonly IRetryService _retryService;

    public string StepName => "Create Backup";
    public int Order => 1;

    public BackupStep(ILogger<BackupStep> logger, IBackupService backupService, IRetryService retryService)
    {
        _logger = logger;
        _backupService = backupService;
        _retryService = retryService;
    }

    public async Task<bool> ExecuteAsync(DeployerSettings settings, BackupInfo? backupInfo = null, CancellationToken cancellationToken = default)
    {
        _logger.LogInformation("Starting {StepName}", StepName);

        try
        {
            if (!Directory.Exists(settings.DestinationPath))
            {
                _logger.LogInformation("Destination path {DestinationPath} does not exist, skipping backup", settings.DestinationPath);
                return true;
            }

            var backup = await _retryService.ExecuteWithRetryAsync(async () =>
            {
                return await _backupService.CreateBackupAsync(settings.DestinationPath, settings.BackupPath, cancellationToken);
            }, settings.DefaultRetryCount, "Create Backup", cancellationToken);

            _logger.LogInformation("Backup created successfully: {BackupName} ({SizeMB:F2} MB)",
                backup.BackupName, backup.SizeBytes / 1024.0 / 1024.0);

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