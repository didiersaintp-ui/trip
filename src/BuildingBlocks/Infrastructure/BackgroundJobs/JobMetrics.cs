using System.Diagnostics.Metrics;

namespace BuildingBlocks.Infrastructure.BackgroundJobs;

/// <summary>
/// Metrics for background jobs
/// </summary>
public class JobMetrics
{
    private readonly Meter _meter;
    private readonly Counter<long> _jobExecutions;
    private readonly Counter<long> _jobFailures;
    private readonly Histogram<double> _jobDuration;
    private readonly Counter<long> _itemsProcessed;
    private readonly Gauge<int> _activeJobs;

    public JobMetrics(IMeterFactory meterFactory)
    {
        _meter = meterFactory.Create("MaaS.BackgroundJobs", "1.0.0");

        _jobExecutions = _meter.CreateCounter<long>(
            "job.executions",
            "executions",
            "Number of job executions");

        _jobFailures = _meter.CreateCounter<long>(
            "job.failures",
            "failures",
            "Number of job failures");

        _jobDuration = _meter.CreateHistogram<double>(
            "job.duration",
            "ms",
            "Job execution duration in milliseconds");

        _itemsProcessed = _meter.CreateCounter<long>(
            "job.items_processed",
            "items",
            "Number of items processed by jobs");

        _activeJobs = _meter.CreateGauge<int>(
            "job.active",
            "jobs",
            "Number of currently executing jobs");
    }

    public void RecordExecution(string jobName, bool success, double durationMs, long itemsProcessed = 0)
    {
        var tags = new KeyValuePair<string, object?>[]
        {
            new("job.name", jobName),
            new("job.success", success)
        };

        _jobExecutions.Add(1, tags);
        _jobDuration.Record(durationMs, tags);

        if (!success)
        {
            _jobFailures.Add(1, new KeyValuePair<string, object?>("job.name", jobName));
        }

        if (itemsProcessed > 0)
        {
            _itemsProcessed.Add(itemsProcessed, new KeyValuePair<string, object?>("job.name", jobName));
        }
    }

    public IDisposable TrackActiveJob(string jobName)
    {
        return new ActiveJobTracker(_activeJobs, jobName);
    }

    private class ActiveJobTracker : IDisposable
    {
        private readonly Gauge<int> _gauge;
        private readonly string _jobName;
        private bool _disposed;

        public ActiveJobTracker(Gauge<int> gauge, string jobName)
        {
            _gauge = gauge;
            _jobName = jobName;
            // Increment would be tracked at the metric collection level
        }

        public void Dispose()
        {
            if (!_disposed)
            {
                _disposed = true;
                // Decrement would be tracked at the metric collection level
            }
        }
    }
}

/// <summary>
/// Job execution result with metrics
/// </summary>
public class JobExecutionResult
{
    public bool Success { get; set; }
    public string? ErrorMessage { get; set; }
    public Exception? Exception { get; set; }
    public long ItemsProcessed { get; set; }
    public long ItemsSucceeded { get; set; }
    public long ItemsFailed { get; set; }
    public TimeSpan Duration { get; set; }
    public Dictionary<string, object> Metadata { get; set; } = new();

    public static JobExecutionResult Successful(long itemsProcessed = 0, long itemsSucceeded = 0)
    {
        return new JobExecutionResult
        {
            Success = true,
            ItemsProcessed = itemsProcessed,
            ItemsSucceeded = itemsSucceeded
        };
    }

    public static JobExecutionResult Failed(string errorMessage, Exception? exception = null)
    {
        return new JobExecutionResult
        {
            Success = false,
            ErrorMessage = errorMessage,
            Exception = exception
        };
    }
}
