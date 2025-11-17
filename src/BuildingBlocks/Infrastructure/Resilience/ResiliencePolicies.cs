using Microsoft.Extensions.Logging;
using Polly;
using Polly.CircuitBreaker;
using Polly.Extensions.Http;
using Polly.Retry;
using Polly.Timeout;

namespace BuildingBlocks.Infrastructure.Resilience;

/// <summary>
/// Provides Polly resilience policies for HTTP clients
/// Implements retry, circuit breaker, timeout, and fallback strategies
/// </summary>
public static class ResiliencePolicies
{
    /// <summary>
    /// Creates a standard retry policy with exponential backoff
    /// Retries 3 times with delays: 2s, 4s, 8s
    /// </summary>
    public static IAsyncPolicy<HttpResponseMessage> GetRetryPolicy(ILogger logger)
    {
        return HttpPolicyExtensions
            .HandleTransientHttpError() // 5xx and 408
            .Or<TimeoutException>()
            .OrResult(msg => msg.StatusCode == System.Net.HttpStatusCode.TooManyRequests)
            .WaitAndRetryAsync(
                retryCount: 3,
                sleepDurationProvider: retryAttempt => TimeSpan.FromSeconds(Math.Pow(2, retryAttempt)),
                onRetry: (outcome, timespan, retryCount, context) =>
                {
                    logger.LogWarning(
                        "HTTP request failed (attempt {RetryCount}/3). Retrying after {Delay}s. Reason: {Reason}",
                        retryCount,
                        timespan.TotalSeconds,
                        outcome.Exception?.Message ?? outcome.Result?.ReasonPhrase ?? "Unknown");
                });
    }

    /// <summary>
    /// Creates a retry policy for 429 (Too Many Requests) with Retry-After header support
    /// </summary>
    public static IAsyncPolicy<HttpResponseMessage> GetRateLimitRetryPolicy(ILogger logger)
    {
        return Policy<HttpResponseMessage>
            .HandleResult(r => r.StatusCode == System.Net.HttpStatusCode.TooManyRequests)
            .WaitAndRetryAsync(
                retryCount: 3,
                sleepDurationProvider: (retryCount, response, context) =>
                {
                    // Check for Retry-After header
                    if (response.Result?.Headers?.RetryAfter?.Delta.HasValue == true)
                    {
                        var retryAfter = response.Result.Headers.RetryAfter.Delta.Value;
                        logger.LogWarning(
                            "Rate limited. Retrying after {RetryAfter}s as specified by server",
                            retryAfter.TotalSeconds);
                        return retryAfter;
                    }

                    // Default exponential backoff
                    var delay = TimeSpan.FromSeconds(Math.Pow(2, retryCount));
                    logger.LogWarning(
                        "Rate limited. Retrying after {Delay}s (attempt {RetryCount}/3)",
                        delay.TotalSeconds,
                        retryCount);
                    return delay;
                },
                onRetry: (outcome, timespan, retryCount, context) =>
                {
                    logger.LogInformation(
                        "Rate limit retry attempt {RetryCount} scheduled",
                        retryCount);
                });
    }

    /// <summary>
    /// Creates a circuit breaker policy
    /// Opens after 5 consecutive failures, stays open for 60s, then allows 1 test request
    /// </summary>
    public static IAsyncPolicy<HttpResponseMessage> GetCircuitBreakerPolicy(ILogger logger)
    {
        return HttpPolicyExtensions
            .HandleTransientHttpError()
            .Or<TimeoutException>()
            .CircuitBreakerAsync(
                handledEventsAllowedBeforeBreaking: 5,
                durationOfBreak: TimeSpan.FromSeconds(60),
                onBreak: (outcome, duration) =>
                {
                    logger.LogError(
                        "Circuit breaker opened due to {ConsecutiveFailures} consecutive failures. Circuit will remain open for {Duration}s. Last error: {Error}",
                        5,
                        duration.TotalSeconds,
                        outcome.Exception?.Message ?? outcome.Result?.ReasonPhrase ?? "Unknown");
                },
                onReset: () =>
                {
                    logger.LogInformation("Circuit breaker reset. Normal operation resumed");
                },
                onHalfOpen: () =>
                {
                    logger.LogInformation("Circuit breaker half-open. Testing with next request");
                });
    }

    /// <summary>
    /// Creates a timeout policy (30 seconds by default)
    /// </summary>
    public static IAsyncPolicy<HttpResponseMessage> GetTimeoutPolicy(TimeSpan timeout, ILogger logger)
    {
        return Policy.TimeoutAsync<HttpResponseMessage>(
            timeout,
            TimeoutStrategy.Pessimistic,
            onTimeoutAsync: (context, timespan, task) =>
            {
                logger.LogWarning(
                    "HTTP request timed out after {Timeout}s. Endpoint: {Endpoint}",
                    timespan.TotalSeconds,
                    context.GetType().Name);
                return Task.CompletedTask;
            });
    }

    /// <summary>
    /// Creates a combined policy with retry, circuit breaker, and timeout
    /// Recommended for most HTTP clients
    /// </summary>
    public static IAsyncPolicy<HttpResponseMessage> GetStandardHttpPolicy(ILogger logger, TimeSpan? timeout = null)
    {
        var timeoutPolicy = GetTimeoutPolicy(timeout ?? TimeSpan.FromSeconds(30), logger);
        var retryPolicy = GetRetryPolicy(logger);
        var rateLimitPolicy = GetRateLimitRetryPolicy(logger);
        var circuitBreakerPolicy = GetCircuitBreakerPolicy(logger);

        // Policy execution order: Timeout -> Retry -> RateLimit -> CircuitBreaker
        // Outer policies wrap inner policies
        return Policy.WrapAsync(timeoutPolicy, retryPolicy, rateLimitPolicy, circuitBreakerPolicy);
    }

    /// <summary>
    /// Creates a policy for critical operations with more aggressive retry
    /// Retries 5 times with longer delays
    /// </summary>
    public static IAsyncPolicy<HttpResponseMessage> GetCriticalOperationPolicy(ILogger logger)
    {
        var retryPolicy = HttpPolicyExtensions
            .HandleTransientHttpError()
            .Or<TimeoutException>()
            .WaitAndRetryAsync(
                retryCount: 5,
                sleepDurationProvider: retryAttempt => TimeSpan.FromSeconds(Math.Pow(2, retryAttempt)),
                onRetry: (outcome, timespan, retryCount, context) =>
                {
                    logger.LogWarning(
                        "Critical operation failed (attempt {RetryCount}/5). Retrying after {Delay}s",
                        retryCount,
                        timespan.TotalSeconds);
                });

        var circuitBreaker = HttpPolicyExtensions
            .HandleTransientHttpError()
            .CircuitBreakerAsync(
                handledEventsAllowedBeforeBreaking: 10, // Higher threshold for critical ops
                durationOfBreak: TimeSpan.FromSeconds(120), // Longer break
                onBreak: (outcome, duration) =>
                {
                    logger.LogError(
                        "Critical operation circuit breaker opened. Duration: {Duration}s",
                        duration.TotalSeconds);
                },
                onReset: () =>
                {
                    logger.LogInformation("Critical operation circuit breaker reset");
                });

        var timeoutPolicy = GetTimeoutPolicy(TimeSpan.FromSeconds(60), logger);

        return Policy.WrapAsync(timeoutPolicy, retryPolicy, circuitBreaker);
    }

    /// <summary>
    /// Creates a policy for fast-fail operations (no retry, short timeout)
    /// Useful for non-critical operations where speed is important
    /// </summary>
    public static IAsyncPolicy<HttpResponseMessage> GetFastFailPolicy(ILogger logger)
    {
        var timeoutPolicy = GetTimeoutPolicy(TimeSpan.FromSeconds(5), logger);

        var circuitBreaker = HttpPolicyExtensions
            .HandleTransientHttpError()
            .CircuitBreakerAsync(
                handledEventsAllowedBeforeBreaking: 3,
                durationOfBreak: TimeSpan.FromSeconds(30),
                onBreak: (outcome, duration) =>
                {
                    logger.LogWarning("Fast-fail circuit breaker opened for {Duration}s", duration.TotalSeconds);
                },
                onReset: () =>
                {
                    logger.LogInformation("Fast-fail circuit breaker reset");
                });

        return Policy.WrapAsync(timeoutPolicy, circuitBreaker);
    }

    /// <summary>
    /// Creates a fallback policy that returns a default response on failure
    /// </summary>
    public static IAsyncPolicy<HttpResponseMessage> GetFallbackPolicy(
        Func<HttpResponseMessage> fallbackResponse,
        ILogger logger)
    {
        return Policy<HttpResponseMessage>
            .Handle<Exception>()
            .FallbackAsync(
                fallbackAction: (cancellationToken) => Task.FromResult(fallbackResponse()),
                onFallbackAsync: (outcome, context) =>
                {
                    logger.LogWarning(
                        "Fallback policy activated due to: {Error}",
                        outcome.Exception?.Message ?? "Unknown error");
                    return Task.CompletedTask;
                });
    }

    /// <summary>
    /// Creates a bulkhead isolation policy to limit concurrent requests
    /// Prevents resource exhaustion by limiting concurrent operations
    /// </summary>
    public static IAsyncPolicy<HttpResponseMessage> GetBulkheadPolicy(
        int maxParallelization,
        int maxQueuingActions,
        ILogger logger)
    {
        return Policy.BulkheadAsync<HttpResponseMessage>(
            maxParallelization: maxParallelization,
            maxQueuingActions: maxQueuingActions,
            onBulkheadRejectedAsync: context =>
            {
                logger.LogWarning(
                    "Bulkhead isolation: Request rejected. Max parallelization: {Max}, Queue full",
                    maxParallelization);
                return Task.CompletedTask;
            });
    }
}

/// <summary>
/// Extension methods for IHttpClientBuilder to easily add resilience policies
/// </summary>
public static class HttpClientResilienceExtensions
{
    /// <summary>
    /// Adds standard resilience policies (retry, circuit breaker, timeout) to HTTP client
    /// </summary>
    public static IHttpClientBuilder AddStandardResilience(
        this IHttpClientBuilder builder,
        ILogger logger,
        TimeSpan? timeout = null)
    {
        builder.AddPolicyHandler(ResiliencePolicies.GetStandardHttpPolicy(logger, timeout));
        return builder;
    }

    /// <summary>
    /// Adds critical operation policies (aggressive retry, robust circuit breaker)
    /// </summary>
    public static IHttpClientBuilder AddCriticalResilience(
        this IHttpClientBuilder builder,
        ILogger logger)
    {
        builder.AddPolicyHandler(ResiliencePolicies.GetCriticalOperationPolicy(logger));
        return builder;
    }

    /// <summary>
    /// Adds fast-fail policies (no retry, short timeout)
    /// </summary>
    public static IHttpClientBuilder AddFastFailResilience(
        this IHttpClientBuilder builder,
        ILogger logger)
    {
        builder.AddPolicyHandler(ResiliencePolicies.GetFastFailPolicy(logger));
        return builder;
    }

    /// <summary>
    /// Adds rate limit handling policy
    /// </summary>
    public static IHttpClientBuilder AddRateLimitHandling(
        this IHttpClientBuilder builder,
        ILogger logger)
    {
        builder.AddPolicyHandler(ResiliencePolicies.GetRateLimitRetryPolicy(logger));
        return builder;
    }

    /// <summary>
    /// Adds bulkhead isolation policy
    /// </summary>
    public static IHttpClientBuilder AddBulkheadIsolation(
        this IHttpClientBuilder builder,
        ILogger logger,
        int maxParallelization = 10,
        int maxQueuingActions = 20)
    {
        builder.AddPolicyHandler(ResiliencePolicies.GetBulkheadPolicy(
            maxParallelization,
            maxQueuingActions,
            logger));
        return builder;
    }
}
