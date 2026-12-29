using System.Text.Json;
using F1Constructors.Core;
using Microsoft.JSInterop;

namespace F1Constructors.Web;

public sealed class BrowserResponseCache : IResponseCache
{
    private const string Prefix = "gridline.cache.";
    private readonly MemoryResponseCache _memory;
    private readonly IJSRuntime _js;
    private readonly IClock _clock;
    private readonly JsonSerializerOptions _json = new() { PropertyNameCaseInsensitive = true };

    public BrowserResponseCache(IClock clock, IJSRuntime js)
    {
        _clock = clock;
        _js = js;
        _memory = new MemoryResponseCache(clock);
    }

    public async Task<CachedResult<T>> GetOrCreateAsync<T>(
        string key,
        TimeSpan timeToLive,
        Func<CancellationToken, Task<T>> factory,
        CancellationToken cancellationToken = default)
    {
        var stored = await ReadAsync<T>(key);
        if (stored is not null)
        {
            _memory.Seed(key, stored.Value, stored.FetchedAt);
        }

        try
        {
            var result = await _memory.GetOrCreateAsync(key, timeToLive, factory, cancellationToken);
            if (!result.IsStale)
            {
                await PersistAsync(key, result);
            }

            return result;
        }
        catch (Exception)
        {
            if (stored is not null)
            {
                return stored with { IsStale = true };
            }

            throw;
        }
    }

    private async Task PersistAsync<T>(string key, CachedResult<T> result)
    {
        try
        {
            var payload = JsonSerializer.Serialize(new StoredEntry<T>(result.Value, result.FetchedAt), _json);
            await _js.InvokeVoidAsync("gridlineStorage.set", Prefix + key, payload);
        }
        catch (JSException)
        {
        }
        catch (InvalidOperationException)
        {
        }
    }

    private async Task<CachedResult<T>?> ReadAsync<T>(string key)
    {
        try
        {
            var json = await _js.InvokeAsync<string?>("gridlineStorage.get", Prefix + key);
            if (string.IsNullOrWhiteSpace(json))
            {
                return null;
            }

            var stored = JsonSerializer.Deserialize<StoredEntry<T>>(json, _json);
            if (stored is null)
            {
                return null;
            }

            var stale = _clock.UtcNow - stored.FetchedAt >= TimeSpan.FromMinutes(10);
            return new CachedResult<T>(stored.Value, stale, stored.FetchedAt);
        }
        catch (Exception)
        {
            return null;
        }
    }

    private sealed record StoredEntry<T>(T Value, DateTimeOffset FetchedAt);
}
