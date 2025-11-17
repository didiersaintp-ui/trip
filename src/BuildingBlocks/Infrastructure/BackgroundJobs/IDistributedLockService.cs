namespace BuildingBlocks.Infrastructure.BackgroundJobs;

/// <summary>
/// Service for distributed locks using Redis
/// </summary>
public interface IDistributedLockService
{
    /// <summary>
    /// Acquire a distributed lock
    /// </summary>
    /// <param name="key">Lock key</param>
    /// <param name="expiryTime">Lock expiry time</param>
    /// <param name="cancellationToken">Cancellation token</param>
    /// <returns>Lock handle or null if lock could not be acquired</returns>
    Task<IDistributedLock?> AcquireLockAsync(
        string key,
        TimeSpan expiryTime,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Try to acquire a distributed lock with retry
    /// </summary>
    Task<IDistributedLock?> TryAcquireLockAsync(
        string key,
        TimeSpan expiryTime,
        TimeSpan waitTime,
        TimeSpan retryTime,
        CancellationToken cancellationToken = default);
}

/// <summary>
/// Represents a distributed lock
/// </summary>
public interface IDistributedLock : IAsyncDisposable
{
    /// <summary>
    /// Lock key
    /// </summary>
    string Key { get; }

    /// <summary>
    /// Whether the lock is still held
    /// </summary>
    bool IsAcquired { get; }

    /// <summary>
    /// Extend the lock expiry time
    /// </summary>
    Task<bool> ExtendAsync(TimeSpan expiryTime, CancellationToken cancellationToken = default);

    /// <summary>
    /// Release the lock
    /// </summary>
    Task ReleaseAsync(CancellationToken cancellationToken = default);
}
