using System.Net;
using F1Constructors.Core;

namespace F1Constructors.Core.Tests;

public class ConstructorsChampionshipClientTests
{
    [Fact]
    public async Task GetAsync_maps_2026_standings_from_sample_json()
    {
        var handler = StubHttpMessageHandler.Json(HttpStatusCode.OK, SamplePayloads.Season2026);
        var client = CreateClient(handler);

        var championship = await client.GetAsync(2026);

        Assert.Equal(2026, championship.Season);
        Assert.Equal(2, championship.Standings.Count);

        var leader = championship.Standings[0];
        Assert.Equal(1, leader.Position);
        Assert.Equal("mercedes", leader.TeamId);
        Assert.Equal("Mercedes Formula 1 Team", leader.TeamName);
        Assert.Equal("Germany", leader.Country);
        Assert.Equal(736m, leader.Points);
        Assert.Equal(13, leader.Wins);

        var second = championship.Standings[1];
        Assert.Equal(2, second.Position);
        Assert.Equal("Scuderia Ferrari", second.TeamName);
        Assert.Equal("Italy", second.Country);
        Assert.Equal(545m, second.Points);
        Assert.Equal(2, second.Wins);
    }

    [Fact]
    public async Task GetAsync_preserves_fractional_points()
    {
        var handler = StubHttpMessageHandler.Json(HttpStatusCode.OK, SamplePayloads.FractionalPoints);
        var client = CreateClient(handler);

        var championship = await client.GetAsync(2021);

        Assert.Equal(613.5m, championship.Standings[0].Points);
    }

    [Fact]
    public async Task GetAsync_requests_the_season_constructors_championship_path()
    {
        var handler = StubHttpMessageHandler.Json(HttpStatusCode.OK, SamplePayloads.Season2026);
        var client = CreateClient(handler);

        await client.GetAsync(2026);

        Assert.NotNull(handler.LastRequest);
        Assert.Equal(HttpMethod.Get, handler.LastRequest.Method);
        Assert.Equal(
            "https://f1api.dev/api/2026/constructors-championship",
            handler.LastRequest.RequestUri?.ToString());
    }

    [Fact]
    public async Task GetAsync_returns_empty_championship_when_the_season_is_missing()
    {
        var handler = StubHttpMessageHandler.Json(HttpStatusCode.NotFound, SamplePayloads.NotFound);
        var client = CreateClient(handler);

        var championship = await client.GetAsync(2027);

        Assert.Equal(2027, championship.Season);
        Assert.True(championship.IsEmpty);
    }

    [Fact]
    public async Task GetAsync_returns_empty_championship_when_the_standings_list_is_empty()
    {
        var handler = StubHttpMessageHandler.Json(HttpStatusCode.OK, SamplePayloads.EmptyStandings);
        var client = CreateClient(handler);

        var championship = await client.GetAsync(2026);

        Assert.Equal(2026, championship.Season);
        Assert.True(championship.IsEmpty);
    }

    [Fact]
    public async Task GetAsync_throws_when_the_api_returns_a_server_error()
    {
        var handler = StubHttpMessageHandler.Json(HttpStatusCode.InternalServerError, """{"message":"Server error"}""");
        var client = CreateClient(handler);

        var error = await Assert.ThrowsAsync<ConstructorsChampionshipException>(
            () => client.GetAsync(2026));

        Assert.Contains("could not be loaded", error.Message, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task GetAsync_throws_when_the_api_rate_limit_is_exceeded()
    {
        var handler = StubHttpMessageHandler.Json((HttpStatusCode)429, "Too Many Requests");
        var client = CreateClient(handler);

        var error = await Assert.ThrowsAsync<ConstructorsChampionshipException>(
            () => client.GetAsync(2026));

        Assert.Contains("could not be loaded", error.Message, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task GetAsync_throws_when_the_response_is_not_valid_json()
    {
        var handler = StubHttpMessageHandler.Json(HttpStatusCode.OK, "not-json");
        var client = CreateClient(handler);

        var error = await Assert.ThrowsAsync<ConstructorsChampionshipException>(
            () => client.GetAsync(2026));

        Assert.Contains("could not be loaded", error.Message, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task GetAsync_skips_null_standing_rows()
    {
        const string json = """
            {
              "season": 2026,
              "constructors_championship": [
                null,
                {
                  "teamId": "mercedes",
                  "points": 736,
                  "position": 1,
                  "wins": 13,
                  "team": { "teamName": "Mercedes Formula 1 Team", "country": "Germany" }
                }
              ]
            }
            """;
        var handler = StubHttpMessageHandler.Json(HttpStatusCode.OK, json);
        var client = CreateClient(handler);

        var championship = await client.GetAsync(2026);

        Assert.Single(championship.Standings);
        Assert.Equal("Mercedes Formula 1 Team", championship.Standings[0].TeamName);
    }

    [Fact]
    public async Task GetAsync_throws_when_the_network_request_fails()
    {
        var handler = new StubHttpMessageHandler(_ => throw new HttpRequestException("network down"));
        var client = CreateClient(handler);

        var error = await Assert.ThrowsAsync<ConstructorsChampionshipException>(
            () => client.GetAsync(2026));

        Assert.Contains("could not be loaded", error.Message, StringComparison.OrdinalIgnoreCase);
    }

    private static ConstructorsChampionshipClient CreateClient(StubHttpMessageHandler handler)
    {
        var http = new HttpClient(handler)
        {
            BaseAddress = new Uri("https://f1api.dev/")
        };
        return new ConstructorsChampionshipClient(http);
    }
}
