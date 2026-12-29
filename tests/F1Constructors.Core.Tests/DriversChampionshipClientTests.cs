using System.Net;
using F1Constructors.Core;

namespace F1Constructors.Core.Tests;

public class DriversChampionshipClientTests
{
    [Fact]
    public async Task GetAsync_maps_2026_standings_from_sample_json()
    {
        var handler = StubHttpMessageHandler.Json(HttpStatusCode.OK, DriverSamplePayloads.Season2026);
        var client = CreateClient(handler);

        var championship = await client.GetAsync(2026);

        Assert.Equal(2026, championship.Season);
        Assert.Equal(2, championship.Standings.Count);

        var leader = championship.Standings[0];
        Assert.Equal(1, leader.Position);
        Assert.Equal("antonelli", leader.DriverId);
        Assert.Equal("Andrea Kimi Antonelli", leader.DriverName);
        Assert.Equal(12, leader.CarNumber);
        Assert.Equal("mercedes", leader.TeamId);
        Assert.Equal("Mercedes Formula 1 Team", leader.TeamName);
        Assert.Equal("Italy", leader.Nationality);
        Assert.Equal(442m, leader.Points);
        Assert.Equal(10, leader.Wins);

        var second = championship.Standings[1];
        Assert.Equal(2, second.Position);
        Assert.Equal("Max Verstappen", second.DriverName);
        Assert.Equal(3, second.CarNumber);
        Assert.Equal("Red Bull Racing", second.TeamName);
        Assert.Equal("Netherlands", second.Nationality);
        Assert.Equal(341m, second.Points);
        Assert.Equal(5, second.Wins);
    }

    [Fact]
    public async Task GetAsync_preserves_fractional_points()
    {
        var handler = StubHttpMessageHandler.Json(HttpStatusCode.OK, DriverSamplePayloads.FractionalPoints);
        var client = CreateClient(handler);

        var championship = await client.GetAsync(2021);

        Assert.Equal(395.5m, championship.Standings[0].Points);
    }

    [Fact]
    public async Task GetAsync_loads_every_driver_across_limit_offset_pages()
    {
        var pageSize = 30;
        var firstPageRows = Enumerable.Range(1, pageSize)
            .Select(position => DriverSamplePayloads.Row(
                position,
                $"driver_{position}",
                "Driver",
                position.ToString(),
                position,
                "Italy",
                "mercedes",
                "Mercedes Formula 1 Team",
                100 - position,
                0))
            .ToArray();
        var secondPageRows = new[]
        {
            DriverSamplePayloads.Row(31, "driver_31", "Ryo", "Hirakawa", null, "Japan", "haas", "Haas F1 Team", 1, 0),
            DriverSamplePayloads.Row(32, "driver_32", "Rafael", "Camara", 51, "Brazil", "haas", "Haas F1 Team", 0, 0)
        };

        var handler = new StubHttpMessageHandler(request =>
        {
            var query = request.RequestUri?.Query ?? string.Empty;
            var json = query.Contains("offset=30", StringComparison.Ordinal)
                ? DriverSamplePayloads.Page(30, pageSize, secondPageRows)
                : DriverSamplePayloads.Page(0, pageSize, firstPageRows);
            return new HttpResponseMessage(HttpStatusCode.OK)
            {
                Content = new StringContent(json, System.Text.Encoding.UTF8, "application/json")
            };
        });
        var client = CreateClient(handler);

        var championship = await client.GetAsync(2026);

        Assert.Equal(32, championship.Standings.Count);
        Assert.Equal("Driver 1", championship.Standings[0].DriverName);
        Assert.Equal("Rafael Camara", championship.Standings[^1].DriverName);
        Assert.Equal(2, handler.Requests.Count);
        Assert.Contains("limit=30", handler.Requests[0].RequestUri?.Query);
        Assert.Contains("offset=0", handler.Requests[0].RequestUri?.Query);
        Assert.Contains("offset=30", handler.Requests[1].RequestUri?.Query);
    }

    [Fact]
    public async Task GetAsync_does_not_treat_page_total_as_the_full_field_size()
    {
        var handler = new StubHttpMessageHandler(request =>
        {
            var query = request.RequestUri?.Query ?? string.Empty;
            string json;
            if (query.Contains("offset=30", StringComparison.Ordinal))
            {
                json = DriverSamplePayloads.Page(
                    30,
                    30,
                    DriverSamplePayloads.Row(31, "driver_31", "Last", "Driver", 99, "Brazil", "haas", "Haas F1 Team", 0, 0));
            }
            else
            {
                var rows = Enumerable.Range(1, 30)
                    .Select(position => DriverSamplePayloads.Row(
                        position,
                        $"driver_{position}",
                        "Driver",
                        position.ToString(),
                        position,
                        "Italy",
                        "mercedes",
                        "Mercedes Formula 1 Team",
                        50,
                        0))
                    .ToArray();
                json = DriverSamplePayloads.Page(0, 30, rows);
            }

            return new HttpResponseMessage(HttpStatusCode.OK)
            {
                Content = new StringContent(json, System.Text.Encoding.UTF8, "application/json")
            };
        });
        var client = CreateClient(handler);

        var championship = await client.GetAsync(2026);

        Assert.Equal(31, championship.Standings.Count);
        Assert.Equal("Last Driver", championship.Standings[^1].DriverName);
    }

    [Fact]
    public async Task GetAsync_sets_gap_to_leader_from_points()
    {
        var handler = StubHttpMessageHandler.Json(HttpStatusCode.OK, DriverSamplePayloads.Season2026);
        var client = CreateClient(handler);

        var championship = await client.GetAsync(2026);

        Assert.Equal(0m, championship.Standings[0].GapToLeader);
        Assert.Equal(101m, championship.Standings[1].GapToLeader);
    }

    [Fact]
    public async Task GetAsync_preserves_fractional_gap_to_leader()
    {
        const string json = """
            {
              "season": 2021,
              "drivers_championship": [
                {
                  "driverId": "leader",
                  "teamId": "red_bull",
                  "points": 395.5,
                  "position": 1,
                  "wins": 10,
                  "driver": { "name": "Max", "surname": "Verstappen", "nationality": "Netherlands", "number": 33 },
                  "team": { "teamName": "Red Bull Racing" }
                },
                {
                  "driverId": "second",
                  "teamId": "mercedes",
                  "points": 387.5,
                  "position": 2,
                  "wins": 9,
                  "driver": { "name": "Lewis", "surname": "Hamilton", "nationality": "Great Britain", "number": 44 },
                  "team": { "teamName": "Mercedes Formula 1 Team" }
                }
              ]
            }
            """;
        var handler = StubHttpMessageHandler.Json(HttpStatusCode.OK, json);
        var client = CreateClient(handler);

        var championship = await client.GetAsync(2021);

        Assert.Equal(0m, championship.Standings[0].GapToLeader);
        Assert.Equal(8.0m, championship.Standings[1].GapToLeader);
    }

    [Fact]
    public async Task GetAsync_requests_the_season_drivers_championship_path()
    {
        var handler = StubHttpMessageHandler.Json(HttpStatusCode.OK, DriverSamplePayloads.Season2026);
        var client = CreateClient(handler);

        await client.GetAsync(2026);

        Assert.NotNull(handler.LastRequest);
        Assert.Equal(HttpMethod.Get, handler.LastRequest.Method);
        Assert.Equal(
            "https://f1api.dev/api/2026/drivers-championship?limit=30&offset=0",
            handler.LastRequest.RequestUri?.ToString());
    }

    [Fact]
    public async Task GetAsync_returns_empty_championship_when_the_season_is_missing()
    {
        var handler = StubHttpMessageHandler.Json(HttpStatusCode.NotFound, DriverSamplePayloads.NotFound);
        var client = CreateClient(handler);

        var championship = await client.GetAsync(2027);

        Assert.Equal(2027, championship.Season);
        Assert.True(championship.IsEmpty);
    }

    [Fact]
    public async Task GetAsync_returns_empty_championship_when_the_standings_list_is_empty()
    {
        var handler = StubHttpMessageHandler.Json(HttpStatusCode.OK, DriverSamplePayloads.EmptyStandings);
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

        var error = await Assert.ThrowsAsync<DriversChampionshipException>(
            () => client.GetAsync(2026));

        Assert.Contains("could not be loaded", error.Message, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task GetAsync_throws_when_the_api_rate_limit_is_exceeded()
    {
        var handler = StubHttpMessageHandler.Json((HttpStatusCode)429, "Too Many Requests");
        var client = CreateClient(handler);

        var error = await Assert.ThrowsAsync<DriversChampionshipException>(
            () => client.GetAsync(2026));

        Assert.Contains("could not be loaded", error.Message, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task GetAsync_throws_when_the_response_is_not_valid_json()
    {
        var handler = StubHttpMessageHandler.Json(HttpStatusCode.OK, "not-json");
        var client = CreateClient(handler);

        var error = await Assert.ThrowsAsync<DriversChampionshipException>(
            () => client.GetAsync(2026));

        Assert.Contains("could not be loaded", error.Message, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task GetAsync_treats_a_later_page_404_as_the_end_of_the_field()
    {
        var handler = new StubHttpMessageHandler(request =>
        {
            var query = request.RequestUri?.Query ?? string.Empty;
            if (query.Contains("offset=30", StringComparison.Ordinal))
            {
                return new HttpResponseMessage(HttpStatusCode.NotFound)
                {
                    Content = new StringContent(DriverSamplePayloads.NotFound, System.Text.Encoding.UTF8, "application/json")
                };
            }

            var rows = Enumerable.Range(1, 30)
                .Select(position => DriverSamplePayloads.Row(
                    position,
                    $"driver_{position}",
                    "Driver",
                    position.ToString(),
                    position,
                    "Italy",
                    "mercedes",
                    "Mercedes Formula 1 Team",
                    100 - position,
                    0))
                .ToArray();
            return new HttpResponseMessage(HttpStatusCode.OK)
            {
                Content = new StringContent(
                    DriverSamplePayloads.Page(0, 30, rows),
                    System.Text.Encoding.UTF8,
                    "application/json")
            };
        });
        var client = CreateClient(handler);

        var championship = await client.GetAsync(2026);

        Assert.Equal(30, championship.Standings.Count);
        Assert.Equal("Driver 1", championship.Standings[0].DriverName);
        Assert.Equal("Driver 30", championship.Standings[^1].DriverName);
        Assert.Equal(2, handler.Requests.Count);
    }

    [Fact]
    public async Task GetAsync_throws_when_a_later_page_fails()
    {
        var handler = new StubHttpMessageHandler(request =>
        {
            var query = request.RequestUri?.Query ?? string.Empty;
            if (query.Contains("offset=30", StringComparison.Ordinal))
            {
                return new HttpResponseMessage(HttpStatusCode.InternalServerError)
                {
                    Content = new StringContent("Server error")
                };
            }

            var rows = Enumerable.Range(1, 30)
                .Select(position => DriverSamplePayloads.Row(
                    position,
                    $"driver_{position}",
                    "Driver",
                    position.ToString(),
                    position,
                    "Italy",
                    "mercedes",
                    "Mercedes Formula 1 Team",
                    50,
                    0))
                .ToArray();
            return new HttpResponseMessage(HttpStatusCode.OK)
            {
                Content = new StringContent(
                    DriverSamplePayloads.Page(0, 30, rows),
                    System.Text.Encoding.UTF8,
                    "application/json")
            };
        });
        var client = CreateClient(handler);

        var error = await Assert.ThrowsAsync<DriversChampionshipException>(
            () => client.GetAsync(2026));

        Assert.Contains("could not be loaded", error.Message, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task GetAsync_skips_null_standing_rows()
    {
        const string json = """
            {
              "season": 2026,
              "drivers_championship": [
                null,
                {
                  "driverId": "antonelli",
                  "teamId": "mercedes",
                  "points": 442,
                  "position": 1,
                  "wins": 10,
                  "driver": { "name": "Andrea", "surname": "Kimi Antonelli", "nationality": "Italy", "number": 12 },
                  "team": { "teamName": "Mercedes Formula 1 Team" }
                }
              ]
            }
            """;
        var handler = StubHttpMessageHandler.Json(HttpStatusCode.OK, json);
        var client = CreateClient(handler);

        var championship = await client.GetAsync(2026);

        Assert.Single(championship.Standings);
        Assert.Equal("Andrea Kimi Antonelli", championship.Standings[0].DriverName);
    }

    [Fact]
    public async Task GetAsync_throws_when_the_network_request_fails()
    {
        var handler = new StubHttpMessageHandler(_ => throw new HttpRequestException("network down"));
        var client = CreateClient(handler);

        var error = await Assert.ThrowsAsync<DriversChampionshipException>(
            () => client.GetAsync(2026));

        Assert.Contains("could not be loaded", error.Message, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task GetAsync_sorts_rows_by_position()
    {
        const string json = """
            {
              "season": 2026,
              "drivers_championship": [
                {
                  "driverId": "max_verstappen",
                  "teamId": "red_bull",
                  "points": 341,
                  "position": 2,
                  "wins": 5,
                  "driver": { "name": "Max", "surname": "Verstappen", "nationality": "Netherlands", "number": 3 },
                  "team": { "teamName": "Red Bull Racing" }
                },
                {
                  "driverId": "antonelli",
                  "teamId": "mercedes",
                  "points": 442,
                  "position": 1,
                  "wins": 10,
                  "driver": { "name": "Andrea", "surname": "Kimi Antonelli", "nationality": "Italy", "number": 12 },
                  "team": { "teamName": "Mercedes Formula 1 Team" }
                }
              ]
            }
            """;
        var handler = StubHttpMessageHandler.Json(HttpStatusCode.OK, json);
        var client = CreateClient(handler);

        var championship = await client.GetAsync(2026);

        Assert.Equal(1, championship.Standings[0].Position);
        Assert.Equal(2, championship.Standings[1].Position);
        Assert.Equal(101m, championship.Standings[1].GapToLeader);
    }

    [Fact]
    public async Task GetAsync_maps_a_missing_car_number_as_null()
    {
        var handler = StubHttpMessageHandler.Json(HttpStatusCode.OK, DriverSamplePayloads.MissingNumber);
        var client = CreateClient(handler);

        var championship = await client.GetAsync(2026);

        Assert.Null(championship.Standings[0].CarNumber);
        Assert.Equal("Ryo Hirakawa", championship.Standings[0].DriverName);
    }

    private static DriversChampionshipClient CreateClient(StubHttpMessageHandler handler)
    {
        var http = new HttpClient(handler)
        {
            BaseAddress = new Uri("https://f1api.dev/")
        };
        return new DriversChampionshipClient(http);
    }
}
