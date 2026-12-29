using System.Net;
using F1Constructors.Core;

namespace F1Constructors.Core.Tests;

public class WeekendResultsClientTests
{
    [Fact]
    public async Task GetAsync_maps_race_and_qualifying_including_dnf()
    {
        var handler = new StubHttpMessageHandler(request =>
        {
            var path = request.RequestUri?.AbsolutePath ?? string.Empty;
            if (path.Contains("/sprint/", StringComparison.Ordinal))
            {
                return new HttpResponseMessage(HttpStatusCode.NotFound)
                {
                    Content = new StringContent(ResultsSamplePayloads.SprintMissing)
                };
            }

            if (path.EndsWith("/qualy", StringComparison.Ordinal))
            {
                return Json(ResultsSamplePayloads.AustraliaQualifying);
            }

            return Json(ResultsSamplePayloads.AustraliaRace);
        });
        var client = CreateClient(handler);

        var weekend = await client.GetAsync(2026, 1);

        Assert.Equal(2026, weekend.Season);
        Assert.Equal(1, weekend.Round);
        Assert.Equal("russell", weekend.Race[0].DriverId);
        Assert.Equal("George Russell", weekend.Race[0].DriverName);
        Assert.Equal(25m, weekend.Race[0].Points);
        Assert.Equal(1, weekend.Race[0].Position);
        Assert.Null(weekend.Race[1].Position);
        Assert.Equal("DNF (0)", weekend.Race[1].Time);
        Assert.Equal("1:18.518", weekend.Qualifying[0].Q3);
        Assert.Null(weekend.Qualifying[1].Q1);
        Assert.Empty(weekend.SprintRace);
        Assert.Empty(weekend.SprintQualifying);
        Assert.False(weekend.HasSprint);
    }

    [Fact]
    public async Task GetAsync_maps_sprint_sessions_when_the_round_held_one()
    {
        var handler = new StubHttpMessageHandler(request =>
        {
            var path = request.RequestUri?.AbsolutePath ?? string.Empty;
            if (path.EndsWith("/sprint/qualy", StringComparison.Ordinal))
            {
                return Json(ResultsSamplePayloads.ChinaSprintQualifying);
            }

            if (path.EndsWith("/sprint/race", StringComparison.Ordinal))
            {
                return Json(ResultsSamplePayloads.ChinaSprint);
            }

            if (path.EndsWith("/qualy", StringComparison.Ordinal))
            {
                return Json(ResultsSamplePayloads.AustraliaQualifying);
            }

            return Json(ResultsSamplePayloads.AustraliaRace);
        });
        var client = CreateClient(handler);

        var weekend = await client.GetAsync(2026, 2);

        Assert.True(weekend.HasSprint);
        Assert.Equal("russell", weekend.SprintRace[0].DriverId);
        Assert.Equal(8m, weekend.SprintRace[0].Points);
        Assert.Equal("1:31.520", weekend.SprintQualifying[0].Q3);
    }

    [Fact]
    public async Task GetAsync_returns_empty_when_race_is_missing()
    {
        var handler = StubHttpMessageHandler.Json(HttpStatusCode.NotFound, ResultsSamplePayloads.SprintMissing);
        var client = CreateClient(handler);

        var weekend = await client.GetAsync(2026, 99);

        Assert.True(weekend.IsEmpty);
    }

    private static HttpResponseMessage Json(string json) =>
        new(HttpStatusCode.OK)
        {
            Content = new StringContent(json, System.Text.Encoding.UTF8, "application/json")
        };

    private static WeekendResultsClient CreateClient(StubHttpMessageHandler handler)
    {
        var http = new HttpClient(handler) { BaseAddress = new Uri("https://f1api.dev/") };
        return new WeekendResultsClient(http);
    }
}
