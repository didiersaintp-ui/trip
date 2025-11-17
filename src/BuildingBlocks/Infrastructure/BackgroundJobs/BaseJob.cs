using BuildingBlocks.Infrastructure.Telemetry;
using Microsoft.Extensions.Logging;
using Polly;
using Polly.Retry;
using Quartz;
using System.Diagnostics;

namespace BuildingBlocks.Infrastructure.BackgroundJobs;

/// <summary>
/// Base class for all background jobs with common functionality
/// </summary>
public abstract class BaseJob : IJob
{
    protected readonly ILogger Logger;
    protected readonly JobMetrics Metrics;
    protected readonly IDistributedLockService? LockService;

    protected BaseJob(
        ILogger logger,
        JobMetrics metrics,
        IDistributedLockService? lockService = null)
    {
        Logger = logger ?? throw new ArgumentNullException(nameof(logger));
        Metrics = metrics ?? throw new ArgumentNullException(nameof(metrics));
        LockService = lockService;
    }

    /// <summary>
    /// Job name for logging and metrics
    /// </summary>
    protected abstract string JobName { get; }

    /// <summary>
    /// Whether to use distributed lock (default: true)
    /// </summary>
    protected virtual bool UseDistributedLock => true;

    /// <summary>
    /// Lock expiry time (default: 30 minutes)
    /// </summary>
    protected virtual TimeSpan LockExpiryTime => TimeSpan.FromMinutes(30);

    /// <summary>
    /// Lock wait time (default: 5 seconds)
    /// </summary>
    protected virtual TimeSpan LockWaitTime => TimeSpan.FromSeconds(5);

    /// <summary>
    /// Lock retry interval (default: 1 second)
    /// </summary>
    protected virtual TimeSpan LockRetryTime => TimeSpan.FromSeconds(1);

    /// <summary>
    /// Maximum retry attempts for transient failures
    /// </summary>
    protected virtual int MaxRetryAttempts => 3;

    /// <summary>
    /// Retry delay strategy
    /// </summary>
    protected virtual Func<int, TimeSpan> RetryDelayStrategy =>
        retryAttempt => TimeSpan.FromSeconds(Math.Pow(2, retryAttempt));

    /// <summary>
    /// Whether to alert on failure
    /// </summary>
    protected virtual bool AlertOnFailure => true;

    /// <summary>
    /// Failure threshold for alerting (percentage)
    /// </summary>
    protected virtual double FailureAlertThreshold => 10.0;

    public async Task Execute(IJobExecutionContext context)
    {
        var stopwatch = Stopwatch.StartNew();
        using var activity = ActivityHelper.StartActivity($"Job.{JobName}", ActivityKind.Internal);
        using var activeJobTracker = Metrics.TrackActiveJob(JobName);

        ActivityHelper.AddTags(
            ("job.name", JobName),
            ("job.fire_instance_id", context.FireInstanceId),
            ("job.fire_time", context.FireTimeUtc));

        Logger.LogInformation(
            "Starting job execution: {JobName} (Instance: {InstanceId})",
            JobName,
            context.FireInstanceId);

        JobExecutionResult result;
        IDistributedLock? distributedLock = null;

        try
        {
            // Acquire distributed lock if required
            if (UseDistributedLock)
            {
                if (LockService == null)
                {
                    throw new InvalidOperationException(
                        $"Job {JobName} requires distributed lock but IDistributedLockService is not available");
                }

                distributedLock = await LockService.TryAcquireLockAsync(
                    $"job:{JobName}",
                    LockExpiryTime,
                    LockWaitTime,
                    LockRetryTime,
                    context.CancellationToken);

                if (distributedLock == null)
                {
                    Logger.LogWarning(
                        "Could not acquire lock for job {JobName}. Another instance may be running.",
                        JobName);
                    return;
                }

                Logger.LogDebug("Acquired distributed lock for job {JobName}", JobName);
            }

            // Execute job with retry policy
            var retryPolicy = CreateRetryPolicy();
            result = await retryPolicy.ExecuteAsync(
                async (ct) => await ExecuteJobAsync(context, ct),
                context.CancellationToken);

            stopwatch.Stop();
            result.Duration = stopwatch.Elapsed;

            // Record metrics
            Metrics.RecordExecution(
                JobName,
                result.Success,
                stopwatch.Elapsed.TotalMilliseconds,
                result.ItemsProcessed);

            // Log result
            if (result.Success)
            {
                Logger.LogInformation(
                    "Job {JobName} completed successfully. Duration: {Duration}ms, Items: {Items}, " +
                    "Succeeded: {Succeeded}, Failed: {Failed}",
                    JobName,
                    stopwatch.Elapsed.TotalMilliseconds,
                    result.ItemsProcessed,
                    result.ItemsSucceeded,
                    result.ItemsFailed);

                ActivityHelper.MarkAsSuccess();

                // Check if failure rate exceeds threshold
                if (result.ItemsProcessed > 0)
                {
                    var failureRate = (double)result.ItemsFailed / result.ItemsProcessed * 100;
                    if (AlertOnFailure && failureRate > FailureAlertThreshold)
                    {
                        Logger.LogWarning(
                            "Job {JobName} failure rate ({FailureRate:F2}%) exceeds threshold ({Threshold}%)",
                            JobName,
                            failureRate,
                            FailureAlertThreshold);

                        await SendAlertAsync(
                            $"High failure rate in {JobName}",
                            $"Failure rate: {failureRate:F2}% ({result.ItemsFailed}/{result.ItemsProcessed} items failed)",
                            context.CancellationToken);
                    }
                }
            }
            else
            {
                Logger.LogError(
                    result.Exception,
                    "Job {JobName} failed. Error: {Error}",
                    JobName,
                    result.ErrorMessage);

                ActivityHelper.MarkAsError(result.ErrorMessage);

                if (result.Exception != null)
                {
                    ActivityHelper.RecordException(result.Exception);
                }

                if (AlertOnFailure)
                {
                    await SendAlertAsync(
                        $"Job {JobName} failed",
                        result.ErrorMessage ?? "Unknown error",
                        context.CancellationToken);
                }
            }
        }
        catch (Exception ex)
        {
            stopwatch.Stop();

            Logger.LogError(
                ex,
                "Unhandled exception in job {JobName}",
                JobName);

            ActivityHelper.RecordException(ex);

            Metrics.RecordExecution(
                JobName,
                false,
                stopwatch.Elapsed.TotalMilliseconds);

            if (AlertOnFailure)
            {
                await SendAlertAsync(
                    $"Job {JobName} failed with unhandled exception",
                    ex.Message,
                    context.CancellationToken);
            }

            throw;
        }
        finally
        {
            // Release lock
            if (distributedLock != null)
            {
                await distributedLock.DisposeAsync();
                Logger.LogDebug("Released distributed lock for job {JobName}", JobName);
            }
        }
    }

    /// <summary>
    /// Execute the actual job logic
    /// </summary>
    protected abstract Task<JobExecutionResult> ExecuteJobAsync(
        IJobExecutionContext context,
        CancellationToken cancellationToken);

    /// <summary>
    /// Create retry policy for job execution
    /// </summary>
    protected virtual AsyncRetryPolicy<JobExecutionResult> CreateRetryPolicy()
    {
        return Policy<JobExecutionResult>
            .Handle<Exception>(ex => IsTransientException(ex))
            .WaitAndRetryAsync(
                MaxRetryAttempts,
                RetryDelayStrategy,
                onRetry: (outcome, timespan, retryCount, context) =>
                {
                    Logger.LogWarning(
                        outcome.Exception,
                        "Job {JobName} retry attempt {RetryCount}/{MaxRetries}. Waiting {Delay}ms before next retry.",
                        JobName,
                        retryCount,
                        MaxRetryAttempts,
                        timespan.TotalMilliseconds);
                });
    }

    /// <summary>
    /// Determine if an exception is transient and should be retried
    /// </summary>
    protected virtual bool IsTransientException(Exception exception)
    {
        // Common transient exceptions
        return exception is TimeoutException
            || exception is HttpRequestException
            || exception is TaskCanceledException
            || exception is OperationCanceledException
            || (exception.InnerException != null && IsTransientException(exception.InnerException));
    }

    /// <summary>
    /// Send alert (override in derived classes to implement alerting)
    /// </summary>
    protected virtual Task SendAlertAsync(
        string title,
        string message,
        CancellationToken cancellationToken)
    {
        // Default implementation: just log
        // Override in derived classes to send actual alerts (email, Slack, PagerDuty, etc.)
        Logger.LogWarning("ALERT: {Title} - {Message}", title, message);
        return Task.CompletedTask;
    }
}
