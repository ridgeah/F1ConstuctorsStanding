using System.Net;
using F1Constructors.Core;

namespace F1Constructors.Core.Tests;

public class SeasonsClientTests
{
    [Fact]
    public async Task GetAsync_maps_season_years_newest_first()
    {
        var handler = StubHttpMessageHandler.Json(HttpStatusCode.OK, EntitySamplePayloads.Seasons);
        var http = new HttpClient(handler) { BaseAddress = new Uri("https://f1api.dev/") };
        var client = new SeasonsClient(http);

        var seasons = await client.GetAsync();

        Assert.Equal(2, seasons.Count);
        Assert.Equal(2026, seasons[0].Year);
        Assert.Equal("2026 Formula 1 World Championship", seasons[0].Name);
        Assert.Equal(2025, seasons[1].Year);
        Assert.Contains("limit=100", handler.LastRequest?.RequestUri?.Query);
    }
}
