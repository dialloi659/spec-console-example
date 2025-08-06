using Publisher.Models;

namespace Publisher.Interfaces;

public interface IPublisherService
{
    Task<bool> ExecuteAsync(PublisherOptions options, CancellationToken cancellationToken = default);
}