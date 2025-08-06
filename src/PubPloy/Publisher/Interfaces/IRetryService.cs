namespace Publisher.Interfaces;

public interface IRetryService
{
    Task<T> ExecuteWithRetryAsync<T>(Func<Task<T>> operation, int maxRetries, string operationName, CancellationToken cancellationToken = default);
}