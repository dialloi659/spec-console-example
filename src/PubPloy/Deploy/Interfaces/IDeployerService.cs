using Deploy.Models;

namespace Deploy.Interfaces;

public interface IDeployerService
{
    Task<bool> ExecuteAsync(DeployerOptions options, CancellationToken cancellationToken = default);
}