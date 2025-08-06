using Deploy.Models;

namespace Deploy.Interfaces;

public interface IBackupService
{
    Task<BackupInfo> CreateBackupAsync(string sourcePath, string backupBasePath, CancellationToken cancellationToken = default);
    Task<bool> RestoreFromBackupAsync(BackupInfo backupInfo, string destinationPath, CancellationToken cancellationToken = default);
    string GenerateBackupName();
}
