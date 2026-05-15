using System.Net;
using ElectricityData.Application.Options;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace ElectricityData.Infrastructure.DataGovernmentResource;

public sealed class TransientHttpRetryHandler(
    IOptions<ElectricityImportOptions> options,
    ILogger<TransientHttpRetryHandler> logger) : DelegatingHandler
{
    protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
    {
        var maxAttempts = Math.Max(1, options.Value.HttpRetryAttempts + 1);

        for (var attempt = 1; ; attempt++)
        {
            try
            {
                var response = await base.SendAsync(request, cancellationToken);
                if (!IsRetryable(request.Method, response.StatusCode) || attempt >= maxAttempts)
                {
                    return response;
                }

                var delay = GetRetryDelay(response, attempt);
                logger.LogWarning(
                    "Transient HTTP {StatusCode} from {Method} {RequestUri}; retrying attempt {Attempt}/{MaxAttempts} after {Delay}ms",
                    (int)response.StatusCode,
                    request.Method,
                    request.RequestUri,
                    attempt + 1,
                    maxAttempts,
                    delay.TotalMilliseconds);

                response.Dispose();
                await Task.Delay(delay, cancellationToken);
            }
            catch (Exception ex) when (IsRetryable(request.Method, ex, cancellationToken) && attempt < maxAttempts)
            {
                var delay = GetRetryDelay(null, attempt);
                logger.LogWarning(
                    ex,
                    "Transient HTTP failure from {Method} {RequestUri}; retrying attempt {Attempt}/{MaxAttempts} after {Delay}ms",
                    request.Method,
                    request.RequestUri,
                    attempt + 1,
                    maxAttempts,
                    delay.TotalMilliseconds);

                await Task.Delay(delay, cancellationToken);
            }
        }
    }

    private static bool IsRetryable(HttpMethod method, HttpStatusCode statusCode)
    {
        return IsIdempotent(method) &&
            (statusCode is HttpStatusCode.RequestTimeout or HttpStatusCode.TooManyRequests || (int)statusCode >= 500);
    }

    private static bool IsRetryable(HttpMethod method, Exception exception, CancellationToken cancellationToken)
    {
        return IsIdempotent(method) &&
            !cancellationToken.IsCancellationRequested &&
            exception is HttpRequestException or TaskCanceledException or TimeoutException;
    }

    private static bool IsIdempotent(HttpMethod method)
    {
        return method == HttpMethod.Get ||
            method == HttpMethod.Head ||
            method == HttpMethod.Options ||
            method == HttpMethod.Trace ||
            method == HttpMethod.Put ||
            method == HttpMethod.Delete;
    }

    private static TimeSpan GetRetryDelay(HttpResponseMessage? response, int attempt)
    {
        if (response?.Headers.RetryAfter?.Delta is { } retryAfterDelta)
        {
            return retryAfterDelta;
        }

        if (response?.Headers.RetryAfter?.Date is { } retryAfterDate)
        {
            var delay = retryAfterDate - DateTimeOffset.UtcNow;
            if (delay > TimeSpan.Zero)
            {
                return delay;
            }
        }

        var exponentialDelay = TimeSpan.FromMilliseconds(250 * Math.Pow(2, attempt - 1));
        var jitter = TimeSpan.FromMilliseconds(Random.Shared.Next(0, 100));

        return exponentialDelay + jitter;
    }
}
