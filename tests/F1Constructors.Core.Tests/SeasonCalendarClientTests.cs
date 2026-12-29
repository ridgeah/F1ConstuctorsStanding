using System.Net;
using F1Constructors.Core;

namespace F1Constructors.Core.Tests;

public class SeasonCalendarClientTests
{
    [Fact]
    public async Task GetAsync_maps_rounds_session_times_and_sprint_flag()
    {
        var handler = StubHttpMessageHandler.Json(HttpStatusCode.OK, CalendarSamplePayloads.Season2026TwoRounds);
        var client = CreateClient(handler);

        var calendar = await client.GetAsync(2026);

        Assert.Equal(2026, calendar.Season);
        Assert.Equal(3, calendar.Rounds.Count);

        var australia = calendar.Rounds[0];
        Assert.Equal(1, australia.Round);
        Assert.Equal("albert_park", australia.CircuitId);
        Assert.Equal("russell", australia.WinnerDriverId);
        Assert.Equal("George Russell", australia.WinnerName);
        Assert.False(australia.HasSprint);
        Assert.Equal(new DateTimeOffset(2026, 3, 8, 4, 0, 0, TimeSpan.Zero), australia.RaceStartUtc);
        Assert.Contains(australia.Sessions, session => session.Name == "Qualifying" && session.StartUtc == new DateTimeOffset(2026, 3, 7, 5, 0, 0, TimeSpan.Zero));

        var china = calendar.Rounds[1];
        Assert.True(china.HasSprint);
        Assert.Contains(china.Sessions, session => session.Name == "Sprint" && session.StartUtc == new DateTimeOffset(2026, 3, 14, 3, 0, 0, TimeSpan.Zero));

        var malaysia = calendar.Rounds[2];
        Assert.Null(malaysia.RaceStartUtc);
        Assert.Contains(malaysia.Sessions, session => session.Name == "Race" && session.Date == new DateOnly(2026, 10, 4) && session.StartUtc is null);

        Assert.Equal("api/2026", handler.LastRequest?.RequestUri?.PathAndQuery.TrimStart('/'));
    }

    [Fact]
    public async Task GetCurrentAsync_requests_current_season()
    {
        var handler = StubHttpMessageHandler.Json(HttpStatusCode.OK, CalendarSamplePayloads.Current2026);
        var client = CreateClient(handler);

        var calendar = await client.GetCurrentAsync();

        Assert.Equal(2026, calendar.Season);
        Assert.Equal("api/current", handler.LastRequest?.RequestUri?.PathAndQuery.TrimStart('/'));
    }

    [Fact]
    public async Task GetAsync_returns_empty_calendar_when_season_is_missing()
    {
        var handler = StubHttpMessageHandler.Json(HttpStatusCode.NotFound, CalendarSamplePayloads.NotFound);
        var client = CreateClient(handler);

        var calendar = await client.GetAsync(2027);

        Assert.Equal(2027, calendar.Season);
        Assert.True(calendar.IsEmpty);
    }

    [Fact]
    public async Task GetAsync_throws_on_server_error()
    {
        var handler = StubHttpMessageHandler.Json(HttpStatusCode.InternalServerError, "{}");
        var client = CreateClient(handler);

        await Assert.ThrowsAsync<F1ApiException>(() => client.GetAsync(2026));
    }

    private static SeasonCalendarClient CreateClient(StubHttpMessageHandler handler)
    {
        var http = new HttpClient(handler) { BaseAddress = new Uri("https://f1api.dev/") };
        return new SeasonCalendarClient(http);
    }
}
