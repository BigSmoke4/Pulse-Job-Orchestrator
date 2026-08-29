using StackExchange.Redis;

namespace Pulse.Shared.Infrastructure;

/// <summary>
/// Redis is used for three distinct purposes in Pulse, kept as separate
/// interfaces even though they share one connection, so each module only
/// depends on the capability it actually needs:
///   - IDistributedLockService: mutual exclusion for jobs that must not
///     run concurrently on two workers at once.
///   - IIdempotencyService: "have we already processed this key" checks.
///   - IWorkerHeartbeatCache: fast, short-lived worker liveness data that
///     does not need to hit SQL Server on every heartbeat tick.
/// </summary>
public interface IDistributedLockService
{
    Task<IAsyncDisposable?> TryAcquireAsync(string resource, TimeSpan expiry);
}

public interface IIdempotencyService
{
    Task<bool> TryMarkProcessedAsync(string idempotencyKey, TimeSpan retention);
    Task<bool> HasBeenProcessedAsync(string idempotencyKey);
}

public interface IWorkerHeartbeatCache
{
    Task SetAsync(string workerName, DateTime timestampUtc, TimeSpan ttl);
    Task<DateTime?> GetAsync(string workerName);
}

public class RedisDistributedLockService : IDistributedLockService
{
    private readonly IConnectionMultiplexer _mux;
    public RedisDistributedLockService(IConnectionMultiplexer mux) => _mux = mux;

    public async Task<IAsyncDisposable?> TryAcquireAsync(string resource, TimeSpan expiry)
    {
        var db = _mux.GetDatabase();
        var token = Guid.NewGuid().ToString("N");
        var key = $"pulse:lock:{resource}";
        var acquired = await db.StringSetAsync(key, token, expiry, When.NotExists);
        return acquired ? new RedisLockHandle(db, key, token) : null;
    }

    private class RedisLockHandle : IAsyncDisposable
    {
        private readonly IDatabase _db;
        private readonly string _key;
        private readonly string _token;
        public RedisLockHandle(IDatabase db, string key, string token) { _db = db; _key = key; _token = token; }

        public async ValueTask DisposeAsync()
        {
            const string script = "if redis.call('get', KEYS[1]) == ARGV[1] then return redis.call('del', KEYS[1]) else return 0 end";
            await _db.ScriptEvaluateAsync(script, new RedisKey[] { _key }, new RedisValue[] { _token });
        }
    }
}

public class RedisIdempotencyService : IIdempotencyService
{
    private readonly IConnectionMultiplexer _mux;
    public RedisIdempotencyService(IConnectionMultiplexer mux) => _mux = mux;

    private static string KeyFor(string idempotencyKey) => $"pulse:idempotency:{idempotencyKey}";

    public async Task<bool> TryMarkProcessedAsync(string idempotencyKey, TimeSpan retention)
    {
        var db = _mux.GetDatabase();
        return await db.StringSetAsync(KeyFor(idempotencyKey), DateTime.UtcNow.ToString("O"), retention, When.NotExists);
    }

    public async Task<bool> HasBeenProcessedAsync(string idempotencyKey)
    {
        var db = _mux.GetDatabase();
        return await db.KeyExistsAsync(KeyFor(idempotencyKey));
    }
}

public class RedisWorkerHeartbeatCache : IWorkerHeartbeatCache
{
    private readonly IConnectionMultiplexer _mux;
    public RedisWorkerHeartbeatCache(IConnectionMultiplexer mux) => _mux = mux;

    private static string KeyFor(string workerName) => $"pulse:heartbeat:{workerName}";

    public async Task SetAsync(string workerName, DateTime timestampUtc, TimeSpan ttl)
    {
        var db = _mux.GetDatabase();
        await db.StringSetAsync(KeyFor(workerName), timestampUtc.ToString("O"), ttl);
    }

    public async Task<DateTime?> GetAsync(string workerName)
    {
        var db = _mux.GetDatabase();
        var val = await db.StringGetAsync(KeyFor(workerName));
        return val.HasValue ? DateTime.Parse(val!) : null;
    }
}
