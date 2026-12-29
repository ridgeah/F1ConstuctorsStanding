using F1Constructors.Core;

namespace F1Constructors.Core.Tests;

public class MemoryResponseCacheTests
{
    [Fact]
    public async Task GetOrCreateAsync_returns_cached_value_without_calling_factory_twice()
    {
        var clock = new FixedClock(new DateTimeOffset(2026, 12, 29, 11, 0, 0, TimeSpan.Zero));
        var cache = new MemoryResponseCache(clock);
        var calls = 0;

        var first = await cache.GetOrCreateAsync("standings", TimeSpan.FromMinutes(10), _ =>
        {
            calls++;
            return Task.FromResult("fresh");
        });
        var second = await cache.GetOrCreateAsync("standings", TimeSpan.FromMinutes(10), _ =>
        {
            calls++;
            return Task.FromResult("other");
        });

        Assert.Equal("fresh", first.Value);
        Assert.False(first.IsStale);
        Assert.Equal("fresh", second.Value);
        Assert.Equal(1, calls);
    }

    [Fact]
    public async Task GetOrCreateAsync_returns_stale_value_when_refresh_fails()
    {
        var clock = new FixedClock(new DateTimeOffset(2026, 12, 29, 11, 0, 0, TimeSpan.Zero));
        var cache = new MemoryResponseCache(clock);

        await cache.GetOrCreateAsync("standings", TimeSpan.FromMinutes(10), _ => Task.FromResult("cached"));
        clock.UtcNow = clock.UtcNow.AddMinutes(11);

        var result = await cache.GetOrCreateAsync<string>("standings", TimeSpan.FromMinutes(10), _ =>
            throw new F1ApiException("The API failed."));

        Assert.Equal("cached", result.Value);
        Assert.True(result.IsStale);
    }

    [Fact]
    public async Task GetOrCreateAsync_throws_when_first_load_fails()
    {
        var cache = new MemoryResponseCache(new FixedClock(DateTimeOffset.UtcNow));

        await Assert.ThrowsAsync<F1ApiException>(() =>
            cache.GetOrCreateAsync<string>("missing", TimeSpan.FromMinutes(10), _ =>
                throw new F1ApiException("The API failed.")));
    }

    private sealed class FixedClock : IClock
    {
        public FixedClock(DateTimeOffset utcNow) => UtcNow = utcNow;

        public DateTimeOffset UtcNow { get; set; }
    }
}
