using Microsoft.Extensions.Logging;
using Publisher.Interfaces;

namespace Publisher.Services;

public class RetryService(ILogger<RetryService> logger) : IRetryService
{
    public async Task<T> ExecuteWithRetryAsync<T>(Func<Task<T>> operation, int maxRetries, string operationName, CancellationToken cancellationToken = default)
    {
        var attempt = 0;
        Exception? lastException = null;

        while (attempt <= maxRetries)
        {
            try
            {
                if (attempt > 0)
                {
                    logger.LogInformation("Retrying {OperationName} (attempt {Attempt}/{MaxRetries})", operationName, attempt, maxRetries);
                    await Task.Delay(TimeSpan.FromSeconds(Math.Pow(2, attempt)), cancellationToken); // Exponential backoff
                }

                return await operation();
            }
            catch (Exception ex)
            {
                lastException = ex;
                logger.LogWarning(ex, "Attempt {Attempt} of {OperationName} failed", attempt + 1, operationName);
                attempt++;
            }
        }

        logger.LogError(lastException, "{OperationName} failed after {MaxRetries} retries", operationName, maxRetries);
        throw lastException ?? new InvalidOperationException($"{operationName} failed after {maxRetries} retries");
    }
}