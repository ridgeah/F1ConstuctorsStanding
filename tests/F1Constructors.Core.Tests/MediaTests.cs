using System.Net;
using System.Text.Json;
using F1Constructors.Core;

namespace F1Constructors.Core.Tests;

public class MediaTests
{
    [Fact]
    public async Task Drivers_standings_map_present_null_and_missing_image_fields()
    {
        var handler = StubHttpMessageHandler.Json(HttpStatusCode.OK, """
            {
              "season": 2026,
              "drivers_championship": [
                { "position": 1, "driverId": "antonelli", "teamId": "mercedes", "points": 1, "wins": 0,
                  "driver": { "name": "Andrea", "surname": "Kimi Antonelli", "shortName": "ANT", "image": "https://media.formula1.com/antonelli.jpg" },
                  "team": { "teamName": "Mercedes" } },
                { "position": 2, "driverId": "russell", "teamId": "mercedes", "points": 1, "wins": 0,
                  "driver": { "name": "George", "surname": "Russell", "shortName": "RUS", "image": null },
                  "team": { "teamName": "Mercedes" } },
                { "position": 3, "driverId": "norris", "teamId": "mclaren", "points": 1, "wins": 0,
                  "driver": { "name": "Lando", "surname": "Norris", "shortName": "NOR" },
                  "team": { "teamName": "McLaren" } }
              ]
            }
            """);
        var client = new DriversChampionshipClient(new HttpClient(handler) { BaseAddress = new Uri("https://f1api.dev/") });

        var championship = await client.GetAsync(2026);

        Assert.Equal("https://media.formula1.com/antonelli.jpg", championship.Standings[0].ImageUrl);
        Assert.Equal("ANT", championship.Standings[0].ShortName);
        Assert.Null(championship.Standings[1].ImageUrl);
        Assert.Null(championship.Standings[2].ImageUrl);
    }

    [Fact]
    public async Task Driver_and_team_profiles_map_image_fields()
    {
        var handler = new StubHttpMessageHandler(request =>
        {
            var path = request.RequestUri?.AbsolutePath ?? string.Empty;
            if (path.Contains("/2026/drivers/antonelli", StringComparison.Ordinal))
            {
                return Json(EntitySamplePayloads.AntonelliSeason);
            }

            if (path.Contains("/drivers/antonelli", StringComparison.Ordinal))
            {
                return Json("""
                    { "driver": [ { "driverId": "antonelli", "name": "Andrea", "surname": "Kimi Antonelli", "shortName": "ANT", "image": "https://media.formula1.com/antonelli.jpg" } ] }
                    """);
            }

            if (path.Contains("/drivers", StringComparison.Ordinal))
            {
                return Json("""
                    { "team": { "teamId": "mercedes", "teamName": "Mercedes", "points": 1, "position": 1, "wins": 1 },
                      "drivers": [ { "driver": { "driverId": "antonelli", "name": "Andrea", "surname": "Kimi Antonelli", "number": 12, "points": 1, "position": 1, "wins": 1, "shortName": "ANT", "image": "https://media.formula1.com/antonelli.jpg" } } ] }
                    """);
            }

            return Json(EntitySamplePayloads.MercedesProfile);
        });
        var client = new EntityClient(new HttpClient(handler) { BaseAddress = new Uri("https://f1api.dev/") });

        var driver = await client.GetDriverAsync(2026, "antonelli");
        var team = await client.GetTeamAsync(2026, "mercedes");

        Assert.Equal("https://media.formula1.com/antonelli.jpg", driver.ImageUrl);
        Assert.Equal("https://media.formula1.com/antonelli.jpg", team.Drivers[0].ImageUrl);
        Assert.Equal("ANT", team.Drivers[0].ShortName);
    }

    [Fact]
    public void Placeholder_fallback_path_is_rejected_but_driver_fallback_image_segment_is_kept()
    {
        Assert.True(ImageRules.IsPlaceholder("https://media.formula1.com/d_driver_fallback_image.png/content/dam/fom-website/drivers/2024Drivers/fallback.jpg.img.1920.medium.jpg"));
        Assert.False(ImageRules.IsPlaceholder("https://media.formula1.com/d_driver_fallback_image.png/content/dam/fom-website/drivers/2024Drivers/verstappen.jpg.img.1920.medium.jpg"));
        Assert.True(ImageRules.IsAllowedRemoteUrl("https://media.formula1.com/d_driver_fallback_image.png/content/dam/fom-website/drivers/2024Drivers/verstappen.jpg.img.1920.medium.jpg"));
        Assert.False(ImageRules.IsAllowedRemoteUrl("https://media.formula1.com/d_driver_fallback_image.png/content/dam/fom-website/drivers/2024Drivers/fallback.jpg.img.1920.medium.jpg"));
    }

    [Fact]
    public void Image_selection_follows_local_openf1_f1api_fallback_order()
    {
        var local = new ManifestAsset("images/drivers/max.webp", "Alex", "https://example.com", "Owner", null, null);
        var openF1 = "https://media.formula1.com/openf1.png";
        var f1api = "https://media.formula1.com/f1api.jpg";

        Assert.Equal(ImageSourceKind.Local, ImageSelection.SelectDriver(local, openF1, f1api, true).Kind);
        Assert.Equal(ImageSourceKind.OpenF1, ImageSelection.SelectDriver(null, openF1, f1api, true).Kind);
        Assert.Equal(ImageSourceKind.F1Api, ImageSelection.SelectDriver(null, null, f1api, true).Kind);
        Assert.Equal(ImageSourceKind.Fallback, ImageSelection.SelectDriver(null, null, null, true).Kind);
        Assert.Equal(ImageSourceKind.Fallback, ImageSelection.SelectDriver(null, openF1, f1api, false).Kind);
        Assert.Equal(ImageSourceKind.Local, ImageSelection.SelectTeam(new ManifestAsset("images/teams/ferrari.svg", "Alex", null, "Owner", "light", null)).Kind);
        Assert.Equal(ImageSourceKind.Fallback, ImageSelection.SelectTeam(null).Kind);
    }

    [Fact]
    public void Manifest_supports_season_override_and_rejects_invalid_local_paths()
    {
        var manifest = MediaManifest.Parse("""
            {
              "version": 1,
              "remoteDriverImages": true,
              "drivers": {
                "max_verstappen": {
                  "src": "images/drivers/max.webp",
                  "seasons": { "2025": { "src": "images/drivers/max-2025.webp" } }
                },
                "bad": { "src": "https://evil.example/x.png" },
                "escape": { "src": "images/drivers/../secret.png" }
              },
              "constructors": {
                "ferrari": { "src": "images/teams/ferrari.svg" }
              }
            }
            """);

        Assert.Equal("images/drivers/max-2025.webp", manifest.FindDriver("max_verstappen", 2025)?.Src);
        Assert.Equal("images/drivers/max.webp", manifest.FindDriver("max_verstappen", 2026)?.Src);
        Assert.Null(manifest.FindDriver("bad", 2026));
        Assert.Null(manifest.FindDriver("escape", 2026));
        Assert.False(ImageRules.IsAllowedLocalSrc("/images/drivers/max.webp", "images/drivers"));
        Assert.False(ImageRules.IsAllowedRemoteUrl("http://media.formula1.com/x.jpg"));
        Assert.False(ImageRules.IsAllowedRemoteUrl("https://example.com/x.jpg"));
    }

    [Fact]
    public async Task OpenF1_matches_acronym_skips_missing_pre_2023_404_and_429()
    {
        var clock = new FixedClock(new DateTimeOffset(2026, 12, 20, 0, 0, 0, TimeSpan.Zero));
        var ok = new StubHttpMessageHandler(request =>
        {
            var path = request.RequestUri?.PathAndQuery ?? string.Empty;
            if (path.Contains("/v1/sessions", StringComparison.Ordinal))
            {
                return Json("""
                    [
                      { "meeting_key": 1, "date_end": "2026-03-01T15:00:00+00:00", "is_cancelled": false },
                      { "meeting_key": 1302, "date_end": "2026-12-06T15:00:00+00:00", "is_cancelled": false }
                    ]
                    """);
            }

            return Json("""
                [
                  { "name_acronym": "VER", "headshot_url": "https://media.formula1.com/ver.png", "full_name": "Max Verstappen" },
                  { "name_acronym": "ANT", "headshot_url": "https://media.formula1.com/ant.png", "full_name": "Andrea Kimi Antonelli" }
                ]
                """);
        });
        var client = new OpenF1Client(new HttpClient(ok) { BaseAddress = new Uri("https://api.openf1.org/") }, clock);

        Assert.Equal("https://media.formula1.com/ver.png", await client.FindHeadshotAsync(2026, "VER", "Max Verstappen"));
        Assert.Null(await client.FindHeadshotAsync(2026, "ZZZ", "Nobody"));
        Assert.Null(await client.FindHeadshotAsync(2022, "VER", "Max Verstappen"));

        var missing = new OpenF1Client(
            new HttpClient(StubHttpMessageHandler.Json(HttpStatusCode.NotFound, "{}")) { BaseAddress = new Uri("https://api.openf1.org/") },
            clock);
        Assert.Null(await missing.FindHeadshotAsync(2026, "VER", "Max Verstappen"));

        var limited = new OpenF1Client(
            new HttpClient(StubHttpMessageHandler.Json((HttpStatusCode)429, "{}")) { BaseAddress = new Uri("https://api.openf1.org/") },
            clock);
        Assert.Null(await limited.FindHeadshotAsync(2026, "VER", "Max Verstappen"));
    }

    [Fact]
    public void Old_cached_json_without_image_fields_still_deserialises()
    {
        const string json = """
            { "Position": 1, "DriverId": "antonelli", "DriverName": "Andrea Kimi Antonelli", "CarNumber": 12, "TeamId": "mercedes", "TeamName": "Mercedes", "Nationality": "Italy", "Points": 442, "Wins": 10, "GapToLeader": 0 }
            """;
        var standing = JsonSerializer.Deserialize<DriverStanding>(json);
        Assert.NotNull(standing);
        Assert.Equal("antonelli", standing.DriverId);
        Assert.Null(standing.ImageUrl);
        Assert.Null(standing.ShortName);
    }

    [Fact]
    public void Malformed_or_html_manifest_returns_empty_fallbacks()
    {
        Assert.False(MediaManifest.Parse("<html></html>").RemoteDriverImages);
        Assert.False(MediaManifest.Parse("{").RemoteDriverImages);
        Assert.True(MediaManifest.Parse("""{ "remoteDriverImages": false, "drivers": {}, "constructors": {} }""").RemoteDriverImages is false);
    }

    private static HttpResponseMessage Json(string json) =>
        new(HttpStatusCode.OK) { Content = new StringContent(json, System.Text.Encoding.UTF8, "application/json") };

    private sealed class FixedClock(DateTimeOffset now) : IClock
    {
        public DateTimeOffset UtcNow => now;
    }
}
