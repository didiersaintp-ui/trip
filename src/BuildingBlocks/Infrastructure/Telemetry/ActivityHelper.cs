using System.Diagnostics;

namespace BuildingBlocks.Infrastructure.Telemetry;

/// <summary>
/// Helper class for OpenTelemetry activities (distributed tracing)
/// </summary>
public static class ActivityHelper
{
    private static readonly ActivitySource ActivitySource = new("MaaS.BuildingBlocks", "1.0.0");

    /// <summary>
    /// Start a new activity (span)
    /// </summary>
    public static Activity? StartActivity(
        string name,
        ActivityKind kind = ActivityKind.Internal,
        ActivityContext parentContext = default,
        IEnumerable<KeyValuePair<string, object?>>? tags = null,
        IEnumerable<ActivityLink>? links = null,
        DateTimeOffset startTime = default)
    {
        var activity = parentContext != default
            ? ActivitySource.StartActivity(name, kind, parentContext, tags, links, startTime)
            : ActivitySource.StartActivity(name, kind, default(ActivityContext), tags, links, startTime);

        return activity;
    }

    /// <summary>
    /// Start a new activity with automatic parent context
    /// </summary>
    public static Activity? StartActivity(string name, ActivityKind kind = ActivityKind.Internal)
    {
        return ActivitySource.StartActivity(name, kind);
    }

    /// <summary>
    /// Add a tag to the current activity
    /// </summary>
    public static void AddTag(string key, object? value)
    {
        Activity.Current?.SetTag(key, value);
    }

    /// <summary>
    /// Add multiple tags to the current activity
    /// </summary>
    public static void AddTags(params (string Key, object? Value)[] tags)
    {
        var activity = Activity.Current;
        if (activity == null) return;

        foreach (var (key, value) in tags)
        {
            activity.SetTag(key, value);
        }
    }

    /// <summary>
    /// Add an event to the current activity
    /// </summary>
    public static void AddEvent(string name, DateTimeOffset? timestamp = null, params (string Key, object? Value)[] tags)
    {
        var activity = Activity.Current;
        if (activity == null) return;

        var activityEvent = timestamp.HasValue
            ? new ActivityEvent(name, timestamp.Value, new ActivityTagsCollection(tags.Select(t => new KeyValuePair<string, object?>(t.Key, t.Value))))
            : new ActivityEvent(name, default, new ActivityTagsCollection(tags.Select(t => new KeyValuePair<string, object?>(t.Key, t.Value))));

        activity.AddEvent(activityEvent);
    }

    /// <summary>
    /// Set the status of the current activity
    /// </summary>
    public static void SetStatus(ActivityStatusCode statusCode, string? description = null)
    {
        var activity = Activity.Current;
        if (activity == null) return;

        activity.SetStatus(statusCode, description);
    }

    /// <summary>
    /// Mark the current activity as successful
    /// </summary>
    public static void MarkAsSuccess()
    {
        SetStatus(ActivityStatusCode.Ok);
    }

    /// <summary>
    /// Mark the current activity as failed
    /// </summary>
    public static void MarkAsError(string? description = null)
    {
        SetStatus(ActivityStatusCode.Error, description);
    }

    /// <summary>
    /// Record an exception in the current activity
    /// </summary>
    public static void RecordException(Exception exception, bool escapeException = false)
    {
        var activity = Activity.Current;
        if (activity == null) return;

        var tags = new ActivityTagsCollection
        {
            { "exception.type", exception.GetType().FullName },
            { "exception.message", exception.Message },
            { "exception.stacktrace", exception.StackTrace }
        };

        if (escapeException)
        {
            tags.Add("exception.escaped", true);
        }

        activity.AddEvent(new ActivityEvent("exception", default, tags));
        activity.SetStatus(ActivityStatusCode.Error, exception.Message);
    }

    /// <summary>
    /// Execute an action within an activity scope
    /// </summary>
    public static void ExecuteInActivity(
        string activityName,
        Action action,
        ActivityKind kind = ActivityKind.Internal)
    {
        using var activity = StartActivity(activityName, kind);

        try
        {
            action();
            MarkAsSuccess();
        }
        catch (Exception ex)
        {
            RecordException(ex);
            throw;
        }
    }

    /// <summary>
    /// Execute an async action within an activity scope
    /// </summary>
    public static async Task ExecuteInActivityAsync(
        string activityName,
        Func<Task> action,
        ActivityKind kind = ActivityKind.Internal)
    {
        using var activity = StartActivity(activityName, kind);

        try
        {
            await action();
            MarkAsSuccess();
        }
        catch (Exception ex)
        {
            RecordException(ex);
            throw;
        }
    }

    /// <summary>
    /// Execute a function within an activity scope
    /// </summary>
    public static T ExecuteInActivity<T>(
        string activityName,
        Func<T> func,
        ActivityKind kind = ActivityKind.Internal)
    {
        using var activity = StartActivity(activityName, kind);

        try
        {
            var result = func();
            MarkAsSuccess();
            return result;
        }
        catch (Exception ex)
        {
            RecordException(ex);
            throw;
        }
    }

    /// <summary>
    /// Execute an async function within an activity scope
    /// </summary>
    public static async Task<T> ExecuteInActivityAsync<T>(
        string activityName,
        Func<Task<T>> func,
        ActivityKind kind = ActivityKind.Internal)
    {
        using var activity = StartActivity(activityName, kind);

        try
        {
            var result = await func();
            MarkAsSuccess();
            return result;
        }
        catch (Exception ex)
        {
            RecordException(ex);
            throw;
        }
    }

    /// <summary>
    /// Get the current trace ID
    /// </summary>
    public static string? GetCurrentTraceId()
    {
        return Activity.Current?.TraceId.ToString();
    }

    /// <summary>
    /// Get the current span ID
    /// </summary>
    public static string? GetCurrentSpanId()
    {
        return Activity.Current?.SpanId.ToString();
    }

    /// <summary>
    /// Add baggage to the current activity
    /// </summary>
    public static void AddBaggage(string key, string? value)
    {
        Activity.Current?.AddBaggage(key, value);
    }

    /// <summary>
    /// Get baggage from the current activity
    /// </summary>
    public static string? GetBaggage(string key)
    {
        return Activity.Current?.GetBaggageItem(key);
    }
}

/// <summary>
/// Common telemetry constants
/// </summary>
public static class TelemetryConstants
{
    // Semantic conventions for common attributes
    public const string ServiceName = "service.name";
    public const string ServiceVersion = "service.version";
    public const string ServiceNamespace = "service.namespace";

    // HTTP attributes
    public const string HttpMethod = "http.method";
    public const string HttpUrl = "http.url";
    public const string HttpStatusCode = "http.status_code";
    public const string HttpTarget = "http.target";
    public const string HttpRoute = "http.route";

    // Database attributes
    public const string DbSystem = "db.system";
    public const string DbName = "db.name";
    public const string DbStatement = "db.statement";
    public const string DbOperation = "db.operation";

    // Messaging attributes
    public const string MessagingSystem = "messaging.system";
    public const string MessagingDestination = "messaging.destination";
    public const string MessagingOperation = "messaging.operation";

    // User attributes
    public const string UserId = "user.id";
    public const string UserEmail = "user.email";
    public const string UserRole = "user.role";

    // Custom attributes
    public const string CorrelationId = "correlation.id";
    public const string TenantId = "tenant.id";
    public const string EntityId = "entity.id";
    public const string EntityType = "entity.type";
}
