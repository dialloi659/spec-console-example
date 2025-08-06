using Deploy.Interfaces;
using Deploy.Models;
using Microsoft.Extensions.Logging;

namespace Deploy.Services.Steps;

public class DeployStep : IStepExecutor
{
    private readonly ILogger<DeployStep> _logger;
    private readonly IRetryService _retryService;
    private readonly IBackupService _backupService;

    public string StepName => "Deploy Application";
    public int Order => 2;

    private BackupInfo? _currentBackup;

    public DeployStep(ILogger<DeployStep> logger, IRetryService retryService, IBackupService backupService)
    {
        _logger = logger;
        _retryService = retryService;
        _backupService = backupService;
    }

    public async Task<bool> ExecuteAsync(DeployerSettings settings, BackupInfo? backupInfo = null, CancellationToken cancellationToken = default)
    {
        _logger.LogInformation("Starting {StepName}", StepName);
        _currentBackup = backupInfo;

        try
        {
            await _retryService.ExecuteWithRetryAsync(async () =>
            {
                // Step 1: Clean destination (preserving restore list items)
                await CleanDestinationAsync(settings, cancellationToken);

                // Step 2: Copy from source to destination
                await CopySourceToDestinationAsync(settings, cancellationToken);

                return true;
            }, settings.DefaultRetryCount, "Deploy Application", cancellationToken);

            _logger.LogInformation("{StepName} completed successfully", StepName);
            return true;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "{StepName} failed, attempting to restore from backup", StepName);

            // Attempt to restore from backup
            if (_currentBackup != null)
            {
                _logger.LogInformation("Restoring from backup: {BackupName}", _currentBackup.BackupName);
                var restoreSuccess = await _backupService.RestoreFromBackupAsync(_currentBackup, settings.DestinationPath, cancellationToken);

                if (restoreSuccess)
                {
                    _logger.LogInformation("Successfully restored from backup");
                }
                else
                {
                    _logger.LogError("Failed to restore from backup");
                }
            }

            return false;
        }
    }

    private async Task CleanDestinationAsync(DeployerSettings settings, CancellationToken cancellationToken)
    {
        _logger.LogDebug("Cleaning destination directory, preserving restore list items");

        await Task.Run(() =>
        {
            if (!Directory.Exists(settings.DestinationPath))
            {
                _logger.LogDebug("Creating destination directory: {DestinationPath}", settings.DestinationPath);
                Directory.CreateDirectory(settings.DestinationPath);
                return;
            }

            var destinationDir = new DirectoryInfo(settings.DestinationPath);
            var restoreItems = settings.RestoreList.Select(item =>
                Path.GetFullPath(Path.Combine(settings.DestinationPath, item))).ToHashSet();

            // Delete files not in restore list
            foreach (var file in destinationDir.GetFiles("*", SearchOption.TopDirectoryOnly))
            {
                if (!restoreItems.Contains(file.FullName))
                {
                    _logger.LogDebug("Deleting file: {FilePath}", file.FullName);
                    file.Delete();
                }
                else
                {
                    _logger.LogDebug("Preserving file: {FilePath}", file.FullName);
                }
            }

            // Delete directories not in restore list
            foreach (var dir in destinationDir.GetDirectories("*", SearchOption.TopDirectoryOnly))
            {
                if (!restoreItems.Contains(dir.FullName))
                {
                    _logger.LogDebug("Deleting directory: {DirectoryPath}", dir.FullName);
                    dir.Delete(true);
                }
                else
                {
                    _logger.LogDebug("Preserving directory: {DirectoryPath}", dir.FullName);
                }
            }
        }, cancellationToken);
    }

    private async Task CopySourceToDestinationAsync(DeployerSettings settings, CancellationToken cancellationToken)
    {
        _logger.LogDebug("Copying from {SourcePath} to {DestinationPath}", settings.SourcePath, settings.DestinationPath);

        await Task.Run(() =>
        {
            if (!Directory.Exists(settings.SourcePath))
            {
                throw new DirectoryNotFoundException($"Source directory not found: {settings.SourcePath}");
            }

            CopyDirectory(settings.SourcePath, settings.DestinationPath, true);
        }, cancellationToken);
    }

    private void CopyDirectory(string sourceDir, string destinationDir, bool recursive)
    {
        var dir = new DirectoryInfo(sourceDir);

        if (!dir.Exists)
        {
            throw new DirectoryNotFoundException($"Source directory not found: {dir.FullName}");
        }

        DirectoryInfo[] dirs = dir.GetDirectories();

        Directory.CreateDirectory(destinationDir);

        foreach (FileInfo file in dir.GetFiles())
        {
            string targetFilePath = Path.Combine(destinationDir, file.Name);
            _logger.LogDebug("Copying file: {SourceFile} -> {TargetFile}", file.FullName, targetFilePath);
            file.CopyTo(targetFilePath, true);
        }

        if (recursive)
        {
            foreach (DirectoryInfo subDir in dirs)
            {
                string newDestinationDir = Path.Combine(destinationDir, subDir.Name);
                CopyDirectory(subDir.FullName, newDestinationDir, true);
            }
        }
    }
}
