using Microsoft.Extensions.Logging;
using StackExchange.Redis;

namespace BuildingBlocks.Infrastructure.BackgroundJobs;

/// <summary>
/// Redis implementation of distributed lock service
/// </summary>
public class RedisDistributedLockService : IDistributedLockService
{
    private readonly IConnectionMultiplexer _redis;
    private readonly ILogger<RedisDistributedLockService> _logger;

    public RedisDistributedLockService(
        IConnectionMultiplexer redis,
        ILogger<RedisDistributedLockService> logger)
    {
        _redis = redis ?? throw new ArgumentNullException(nameof(redis));
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
    }

    public async Task<IDistributedLock?> AcquireLockAsync(
        string key,
        TimeSpan expiryTime,
        CancellationToken cancellationToken = default)
    {
        var lockKey = $"lock:{key}";
        var lockValue = Guid.NewGuid().ToString();
        var database = _redis.GetDatabase();

        try
        {
            var acquired = await database.StringSetAsync(
                lockKey,
                lockValue,
                expiryTime,
                When.NotExists);

            if (acquired)
            {
                _logger.LogDebug("Acquired distributed lock: {LockKey}", lockKey);
                return new RedisDistributedLock(database, lockKey, lockValue, _logger);
            }

            _logger.LogDebug("Failed to acquire distributed lock: {LockKey}", lockKey);
            return null;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error acquiring distributed lock: {LockKey}", lockKey);
            return null;
        }
    }

    public async Task<IDistributedLock?> TryAcquireLockAsync(
        string key,
        TimeSpan expiryTime,
        TimeSpan waitTime,
        TimeSpan retryTime,
        CancellationToken cancellationToken = default)
    {
        var endTime = DateTime.UtcNow.Add(waitTime);

        while (DateTime.UtcNow < endTime)
        {
            var lockHandle = await AcquireLockAsync(key, expiryTime, cancellationToken);
            if (lockHandle != null)
            {
                return lockHandle;
            }

            if (cancellationToken.IsCancellationRequested)
            {
                return null;
            }

            await Task.Delay(retryTime, cancellationToken);
        }

        _logger.LogWarning(
            "Could not acquire distributed lock after waiting {WaitTime}ms: {LockKey}",
            waitTime.TotalMilliseconds,
            key);

        return null;
    }

    private class RedisDistributedLock : IDistributedLock
    {
        private readonly IDatabase _database;
        private readonly string _key;
        private readonly string _value;
        private readonly ILogger _logger;
        private bool _isReleased;

        public string Key => _key;
        public bool IsAcquired => !_isReleased;

        public RedisDistributedLock(
            IDatabase database,
            string key,
            string value,
            ILogger logger)
        {
            _database = database;
            _key = key;
            _value = value;
            _logger = logger;
        }

        public async Task<bool> ExtendAsync(TimeSpan expiryTime, CancellationToken cancellationToken = default)
        {
            if (_isReleased)
            {
                return false;
            }

            try
            {
                var result = await _database.StringGetAsync(_key);
                if (result == _value)
                {
                    await _database.KeyExpireAsync(_key, expiryTime);
                    _logger.LogDebug("Extended lock: {LockKey}", _key);
                    return true;
                }

                _logger.LogWarning("Lock value mismatch when extending: {LockKey}", _key);
                return false;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error extending lock: {LockKey}", _key);
                return false;
            }
        }

        public async Task ReleaseAsync(CancellationToken cancellationToken = default)
        {
            if (_isReleased)
            {
                return;
            }

            try
            {
                // Use Lua script to ensure we only delete if the value matches
                const string script = @"
                    if redis.call('get', KEYS[1]) == ARGV[1] then
                        return redis.call('del', KEYS[1])
                    else
                        return 0
                    end";

                var result = await _database.ScriptEvaluateAsync(
                    script,
                    new RedisKey[] { _key },
                    new RedisValue[] { _value });

                _isReleased = true;

                if ((int)result == 1)
                {
                    _logger.LogDebug("Released lock: {LockKey}", _key);
                }
                else
                {
                    _logger.LogWarning("Lock was already released or expired: {LockKey}", _key);
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error releasing lock: {LockKey}", _key);
            }
        }

        public async ValueTask DisposeAsync()
        {
            await ReleaseAsync();
        }
    }
}
