using Deploy.Models;

namespace Deploy.Interfaces;

public interface IStepExecutor
{
    Task<bool> ExecuteAsync(DeployerSettings settings, BackupInfo? backupInfo = null, CancellationToken cancellationToken = default);
    string StepName { get; }
    int Order { get; }
}