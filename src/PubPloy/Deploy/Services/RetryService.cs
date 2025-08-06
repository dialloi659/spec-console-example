using Deploy.Interfaces;
using Microsoft.Extensions.Logging;

namespace Deploy.Services;

public class RetryService : IRetryService
{
    private readonly ILogger<RetryService> _logger;

    public RetryService(ILogger<RetryService> logger)
    {
        _logger = logger;
    }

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
                    _logger.LogInformation("Retrying {OperationName} (attempt {Attempt}/{MaxRetries})", operationName, attempt, maxRetries);
                    await Task.Delay(TimeSpan.FromSeconds(Math.Pow(2, attempt)), cancellationToken); // Exponential backoff
                }

                return await operation();
            }
            catch (Exception ex)
            {
                lastException = ex;
                _logger.LogWarning(ex, "Attempt {Attempt} of {OperationName} failed", attempt + 1, operationName);
                attempt++;
            }
        }

        _logger.LogError(lastException, "{OperationName} failed after {MaxRetries} retries", operationName, maxRetries);
        throw lastException ?? new InvalidOperationException($"{operationName} failed after {maxRetries} retries");
    }
}
