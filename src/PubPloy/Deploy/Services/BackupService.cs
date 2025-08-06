using Deploy.Interfaces;
using Deploy.Models;
using Microsoft.Extensions.Logging;

namespace Deploy.Services;

public class BackupService : IBackupService
{
    private readonly ILogger<BackupService> _logger;

    public BackupService(ILogger<BackupService> logger)
    {
        _logger = logger;
    }

    public async Task<BackupInfo> CreateBackupAsync(string sourcePath, string backupBasePath, CancellationToken cancellationToken = default)
    {
        var backupName = GenerateBackupName();
        var backupPath = Path.Combine(backupBasePath, backupName);

        _logger.LogInformation("Creating backup: {BackupName}", backupName);
        _logger.LogDebug("Backup source: {SourcePath}", sourcePath);
        _logger.LogDebug("Backup destination: {BackupPath}", backupPath);

        await Task.Run(() =>
        {
            Directory.CreateDirectory(backupBasePath);
            CopyDirectory(sourcePath, backupPath, true);
        }, cancellationToken);

        var backupInfo = new BackupInfo
        {
            BackupName = backupName,
            BackupPath = backupPath,
            CreatedAt = DateTime.Now,
            SizeBytes = GetDirectorySize(backupPath)
        };

        _logger.LogInformation("Backup created successfully: {BackupName} ({SizeMB:F2} MB)",
            backupName, backupInfo.SizeBytes / 1024.0 / 1024.0);

        return backupInfo;
    }

    public async Task<bool> RestoreFromBackupAsync(BackupInfo backupInfo, string destinationPath, CancellationToken cancellationToken = default)
    {
        try
        {
            _logger.LogInformation("Restoring from backup: {BackupName}", backupInfo.BackupName);

            await Task.Run(() =>
            {
                if (Directory.Exists(destinationPath))
                {
                    Directory.Delete(destinationPath, true);
                }

                CopyDirectory(backupInfo.BackupPath, destinationPath, true);
            }, cancellationToken);

            _logger.LogInformation("Restore completed successfully");
            return true;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to restore from backup: {BackupName}", backupInfo.BackupName);
            return false;
        }
    }

    public string GenerateBackupName()
    {
        var timestamp = DateTime.Now.ToString("yyyyMMdd_HHmmss");
        return $"backup_{timestamp}";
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

    private static long GetDirectorySize(string directoryPath)
    {
        var directory = new DirectoryInfo(directoryPath);
        return directory.GetFiles("*", SearchOption.AllDirectories).Sum(file => file.Length);
    }
}
