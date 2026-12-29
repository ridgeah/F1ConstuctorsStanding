using System.Net;
using F1Constructors.Core;

namespace F1Constructors.Core.Tests;

public class EntityClientTests
{
    [Fact]
    public async Task GetDriverAsync_maps_profile_and_season_results_including_sprint()
    {
        var handler = new StubHttpMessageHandler(request =>
        {
            var path = request.RequestUri?.AbsolutePath ?? string.Empty;
            if (path.Contains("/2026/drivers/antonelli", StringComparison.Ordinal))
            {
                return Json(EntitySamplePayloads.AntonelliSeason);
            }

            return Json(EntitySamplePayloads.AntonelliProfile);
        });
        var client = CreateClient(handler);

        var page = await client.GetDriverAsync(2026, "antonelli");

        Assert.Equal("Andrea Kimi Antonelli", page.DriverName);
        Assert.Equal(12, page.CarNumber);
        Assert.Equal("mercedes", page.TeamId);
        Assert.Equal(2, page.Results.Count);
        Assert.Equal(2, page.Results[0].FinishPosition);
        Assert.Equal(1, page.Results[1].FinishPosition);
        Assert.Equal(5, page.Results[1].SprintFinishPosition);
        Assert.Equal(4m, page.Results[1].SprintPoints);
    }

    [Fact]
    public async Task GetTeamAsync_maps_team_and_season_drivers()
    {
        var handler = new StubHttpMessageHandler(request =>
        {
            var path = request.RequestUri?.AbsolutePath ?? string.Empty;
            if (path.Contains("/drivers", StringComparison.Ordinal))
            {
                return Json(EntitySamplePayloads.MercedesSeasonDrivers);
            }

            return Json(EntitySamplePayloads.MercedesProfile);
        });
        var client = CreateClient(handler);

        var page = await client.GetTeamAsync(2026, "mercedes");

        Assert.Equal("Mercedes Formula 1 Team", page.TeamName);
        Assert.Equal(1, page.ChampionshipPosition);
        Assert.Equal(736m, page.Points);
        Assert.Equal(2, page.Drivers.Count);
        Assert.Contains(page.Drivers, driver => driver.DriverId == "antonelli" && driver.Points == 442m);
    }

    [Fact]
    public async Task GetCircuitAsync_maps_integer_length()
    {
        var handler = StubHttpMessageHandler.Json(HttpStatusCode.OK, EntitySamplePayloads.AlbertPark);
        var client = CreateClient(handler);

        var page = await client.GetCircuitAsync("albert_park");

        Assert.Equal("Albert Park Circuit", page.CircuitName);
        Assert.Equal(5278, page.LengthMetres);
        Assert.Equal(14, page.Corners);
        Assert.Equal("1:19:813", page.LapRecord);
    }

    [Fact]
    public async Task GetDriverAsync_returns_missing_when_profile_is_404()
    {
        var handler = StubHttpMessageHandler.Json(HttpStatusCode.NotFound, "{}");
        var client = CreateClient(handler);

        var page = await client.GetDriverAsync(2026, "unknown");

        Assert.True(page.IsMissing);
    }

    private static HttpResponseMessage Json(string json) =>
        new(HttpStatusCode.OK)
        {
            Content = new StringContent(json, System.Text.Encoding.UTF8, "application/json")
        };

    private static EntityClient CreateClient(StubHttpMessageHandler handler)
    {
        var http = new HttpClient(handler) { BaseAddress = new Uri("https://f1api.dev/") };
        return new EntityClient(http);
    }
}
