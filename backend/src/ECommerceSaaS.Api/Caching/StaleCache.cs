using System.Collections.Concurrent;
using ECommerceSaaS.Infrastructure.Generated;
using Microsoft.EntityFrameworkCore;

namespace ECommerceSaaS.Api.Caching;

/// <summary>
/// The last answer to every cached read, kept in memory so the API can reply while the free-tier
/// database is asleep. A fresh entry is returned as is; a stale one is returned at once and
/// refreshed behind the reply - but only while the database is already awake, because the free
/// tier rations awake hours and a read must never be what wakes it. Only a miss waits for the
/// database. Any write for an account marks that account's entries stale (see
/// <see cref="Middleware.CacheInvalidationMiddleware"/>).
/// </summary>
public sealed class StaleCache
{
    private const int MaxEntries = 4000;

    private readonly ConcurrentDictionary<string, Entry> _entries = new(StringComparer.Ordinal);
    private readonly ConcurrentDictionary<string, Task> _refreshing = new(StringComparer.Ordinal);
    private readonly IServiceScopeFactory _scopes;
    private readonly DatabaseWaker _waker;
    private readonly ILogger<StaleCache> _logger;

    public StaleCache(IServiceScopeFactory scopes, DatabaseWaker waker, ILogger<StaleCache> logger)
    {
        _scopes = scopes;
        _waker = waker;
        _logger = logger;
    }

    public async Task<T> GetAsync<T>(string key, TimeSpan fresh, Func<IServiceProvider, CancellationToken, Task<T>> load, CancellationToken ct) where T : class
    {
        if (_entries.TryGetValue(key, out var entry) && entry.Value is T hit)
        {
            if (DateTime.UtcNow - entry.FetchedAt > fresh && _waker.IsAwake)
            {
                Refresh(key, load);
            }

            return hit;
        }

        using var scope = _scopes.CreateScope();
        var value = await load(scope.ServiceProvider, ct);
        _waker.Touch();
        Store(key, value);
        return value;
    }

    /// <summary>
    /// Drops every entry whose key starts with <paramref name="prefix"/>. After a write the next read
    /// must come from the database, not from a copy made before the write - and the database is
    /// awake right then, because the write just used it.
    /// </summary>
    public void Remove(string prefix)
    {
        foreach (var key in _entries.Keys.Where(k => k.StartsWith(prefix, StringComparison.Ordinal)).ToList())
        {
            _entries.TryRemove(key, out _);
        }
    }

    /// <summary>Marks every entry whose key starts with <paramref name="prefix"/> as stale.</summary>
    public void Expire(string prefix)
    {
        foreach (var pair in _entries)
        {
            if (pair.Key.StartsWith(prefix, StringComparison.Ordinal))
            {
                pair.Value.FetchedAt = DateTime.MinValue;
            }
        }
    }

    private void Refresh<T>(string key, Func<IServiceProvider, CancellationToken, Task<T>> load) where T : class
    {
        if (!_refreshing.TryAdd(key, Task.CompletedTask))
        {
            return;
        }

        _ = Task.Run(async () =>
        {
            try
            {
                using var scope = _scopes.CreateScope();
                using var timeout = new CancellationTokenSource(TimeSpan.FromMinutes(2));
                Store(key, await load(scope.ServiceProvider, timeout.Token));
                _waker.Touch();
            }
            catch (Exception exception)
            {
                _logger.LogWarning(exception, "Cache refresh failed for {Key}; the stale copy stays", key);
            }
            finally
            {
                _refreshing.TryRemove(key, out _);
            }
        });
    }

    private void Store(string key, object value)
    {
        _entries[key] = new Entry(value);

        if (_entries.Count > MaxEntries)
        {
            foreach (var old in _entries.OrderBy(p => p.Value.FetchedAt).Take(MaxEntries / 10).Select(p => p.Key).ToList())
            {
                _entries.TryRemove(old, out _);
            }
        }
    }

    private sealed class Entry
    {
        public Entry(object value)
        {
            Value = value;
            FetchedAt = DateTime.UtcNow;
        }

        public object Value { get; }

        public DateTime FetchedAt { get; set; }
    }
}

/// <summary>
/// Knows whether the serverless database is awake (it pauses 60 minutes after its last use), and
/// opens one connection in the background when a client says a write is about to happen (the
/// checkout screen opening), so the database resumes while the shopper fills in the address
/// instead of when they press "Place order". Every awake hour is rationed on the free tier, so
/// nothing else - no read, no launch - is allowed to wake it.
/// </summary>
public sealed class DatabaseWaker
{
    private static readonly TimeSpan PauseAfter = TimeSpan.FromMinutes(55);

    private readonly IServiceScopeFactory _scopes;
    private readonly ILogger<DatabaseWaker> _logger;
    private int _waking;
    private DateTime _lastAwake = DateTime.MinValue;

    public DatabaseWaker(IServiceScopeFactory scopes, ILogger<DatabaseWaker> logger)
    {
        _scopes = scopes;
        _logger = logger;
    }

    /// <summary>True while the database is known to be up: something used it within its idle window.</summary>
    public bool IsAwake => DateTime.UtcNow - _lastAwake < PauseAfter;

    public void Wake()
    {
        if (IsAwake || Interlocked.Exchange(ref _waking, 1) == 1)
        {
            return;
        }

        _ = Task.Run(async () =>
        {
            var started = DateTime.UtcNow;
            try
            {
                using var scope = _scopes.CreateScope();
                var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
                using var timeout = new CancellationTokenSource(TimeSpan.FromMinutes(2));
                await db.Database.ExecuteSqlRawAsync("SELECT 1", timeout.Token);
                _lastAwake = DateTime.UtcNow;
                _logger.LogInformation("Database awake after {Ms} ms", (DateTime.UtcNow - started).TotalMilliseconds);
            }
            catch (Exception exception)
            {
                _logger.LogWarning(exception, "Database wake-up failed after {Ms} ms", (DateTime.UtcNow - started).TotalMilliseconds);
            }
            finally
            {
                Interlocked.Exchange(ref _waking, 0);
            }
        });
    }

    /// <summary>Called by anything that just used the database successfully.</summary>
    public void Touch() => _lastAwake = DateTime.UtcNow;
}
