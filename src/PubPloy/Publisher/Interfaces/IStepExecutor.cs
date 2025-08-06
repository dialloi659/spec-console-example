using Publisher.Models;

namespace Publisher.Interfaces;

public interface IStepExecutor
{
    Task<bool> ExecuteAsync(PublisherSettings settings, CancellationToken cancellationToken = default);
    string StepName { get; }
    int Order { get; }
}