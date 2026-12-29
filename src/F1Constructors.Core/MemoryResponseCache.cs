using System.Collections.Concurrent;

namespace F1Constructors.Core;

public sealed class MemoryResponseCache : IResponseCache
{
    private readonly ConcurrentDictionary<string, CacheEntry> _entries = new(StringComparer.Ordinal);
    private readonly IClock _clock;

    public MemoryResponseCache(IClock clock)
    {
        _clock = clock;
    }

    public void Seed<T>(string key, T value, DateTimeOffset fetchedAt)
    {
        _entries[key] = new CacheEntry(value!, fetchedAt);
    }

    public async Task<CachedResult<T>> GetOrCreateAsync<T>(
        string key,
        TimeSpan timeToLive,
        Func<CancellationToken, Task<T>> factory,
        CancellationToken cancellationToken = default)
    {
        if (_entries.TryGetValue(key, out var existing) && existing.Value is T cached)
        {
            if (_clock.UtcNow - existing.FetchedAt < timeToLive)
            {
                return new CachedResult<T>(cached, IsStale: false, existing.FetchedAt);
            }

            try
            {
                var refreshed = await factory(cancellationToken);
                var fetchedAt = _clock.UtcNow;
                _entries[key] = new CacheEntry(refreshed!, fetchedAt);
                return new CachedResult<T>(refreshed, IsStale: false, fetchedAt);
            }
            catch (OperationCanceledException)
            {
                throw;
            }
            catch (Exception) when (existing.Value is T)
            {
                return new CachedResult<T>(cached, IsStale: true, existing.FetchedAt);
            }
        }

        var created = await factory(cancellationToken);
        var createdAt = _clock.UtcNow;
        _entries[key] = new CacheEntry(created!, createdAt);
        return new CachedResult<T>(created, IsStale: false, createdAt);
    }

    private sealed record CacheEntry(object Value, DateTimeOffset FetchedAt);
}
