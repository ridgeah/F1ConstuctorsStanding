using System.Net;
using System.Text;
using F1Constructors.Core;

namespace F1Constructors.Core.Tests;

public class SessionGraphTests
{
    private static readonly DateTimeOffset Now = new(2026, 12, 20, 12, 0, 0, TimeSpan.Zero);

    [Fact]
    public void Normal_weekend_maps_race_by_start_time_and_keeps_meeting_sessions()
    {
        var weekend = Weekend(2, "China", "Shanghai", new DateTimeOffset(2025, 3, 23, 7, 0, 0, TimeSpan.Zero), new DateOnly(2025, 3, 23), true);
        var match = SessionGraphResolver.MatchRace(weekend, Meetings(), Sessions());

        Assert.Equal(SessionGraphStatus.Ok, match.Status);
        Assert.Equal(9998, match.Value!.SessionKey);
        Assert.Equal(1255, match.Value.MeetingKey);
        var names = SessionGraphResolver.WeekendSessions(match.Value.MeetingKey, Sessions(), weekend.HasSprint)
            .Select(item => item.DisplayName)
            .ToArray();
        Assert.Equal(["Race", "Qualifying", "Sprint", "Sprint qualifying"], names);
    }

    [Fact]
    public void Non_sprint_weekend_lists_only_race_and_qualifying()
    {
        var weekend = Weekend(1, "Australia", "Melbourne", new DateTimeOffset(2025, 3, 16, 4, 0, 0, TimeSpan.Zero), new DateOnly(2025, 3, 16), false);
        var match = SessionGraphResolver.MatchRace(weekend, Meetings(), Sessions());
        var names = SessionGraphResolver.WeekendSessions(match.Value!.MeetingKey, Sessions(), weekend.HasSprint)
            .Select(item => item.DisplayName)
            .ToArray();
        Assert.Equal(["Race", "Qualifying"], names);
    }

    [Fact]
    public void Unsorted_session_keys_still_match_by_start_time()
    {
        var weekend = Weekend(2, "China", "Shanghai", new DateTimeOffset(2025, 3, 23, 7, 0, 0, TimeSpan.Zero), new DateOnly(2025, 3, 23), true);
        var shuffled = Sessions().Reverse().ToList();
        var match = SessionGraphResolver.MatchRace(weekend, Meetings(), shuffled);
        Assert.Equal(9998, match.Value!.SessionKey);
    }

    [Fact]
    public void Pre_season_testing_without_a_race_session_does_not_match()
    {
        var weekend = Weekend(1, "Bahrain", "Sakhir", new DateTimeOffset(2025, 2, 26, 15, 0, 0, TimeSpan.Zero), new DateOnly(2025, 2, 26), false);
        var meetings = new[]
        {
            new OpenF1Meeting(900, "Pre-Season Testing", 2025, "Bahrain", "Sakhir", "Sakhir", new DateTimeOffset(2025, 2, 26, 7, 0, 0, TimeSpan.Zero), new DateTimeOffset(2025, 2, 28, 15, 0, 0, TimeSpan.Zero), false)
        };
        var sessions = new[]
        {
            Session(1, 900, "Practice 1", "Practice", new DateTimeOffset(2025, 2, 26, 7, 0, 0, TimeSpan.Zero), new DateTimeOffset(2025, 2, 26, 8, 0, 0, TimeSpan.Zero), "Bahrain", "Sakhir", "Sakhir")
        };
        var match = SessionGraphResolver.MatchRace(weekend, meetings, sessions);
        Assert.Equal(SessionGraphStatus.NoSession, match.Status);
    }

    [Fact]
    public void Cancelled_meeting_is_ignored()
    {
        var weekend = Weekend(2, "China", "Shanghai", new DateTimeOffset(2025, 3, 23, 7, 0, 0, TimeSpan.Zero), new DateOnly(2025, 3, 23), true);
        var meetings = Meetings().Select(item => item.MeetingKey == 1255 ? item with { IsCancelled = true } : item).ToList();
        var match = SessionGraphResolver.MatchRace(weekend, meetings, Sessions());
        Assert.Equal(SessionGraphStatus.NoSession, match.Status);
    }

    [Fact]
    public void Date_only_calendar_entry_matches_within_one_utc_day()
    {
        var weekend = Weekend(2, "China", "Shanghai", null, new DateOnly(2025, 3, 23), true);
        var match = SessionGraphResolver.MatchRace(weekend, Meetings(), Sessions());
        Assert.Equal(9998, match.Value!.SessionKey);
    }

    [Fact]
    public void Night_race_matches_when_utc_date_differs_from_local_date()
    {
        var weekend = Weekend(22, "United States", "Las Vegas", null, new DateOnly(2025, 11, 22), false);
        var meetings = new[]
        {
            new OpenF1Meeting(1274, "Las Vegas Grand Prix", 2025, "United States", "Las Vegas", "Las Vegas", new DateTimeOffset(2025, 11, 20, 4, 30, 0, TimeSpan.Zero), new DateTimeOffset(2025, 11, 23, 6, 0, 0, TimeSpan.Zero), false)
        };
        var sessions = new[]
        {
            Session(9858, 1274, "Race", "Race", new DateTimeOffset(2025, 11, 23, 4, 0, 0, TimeSpan.Zero), new DateTimeOffset(2025, 11, 23, 6, 0, 0, TimeSpan.Zero), "United States", "Las Vegas", "Las Vegas")
        };
        var match = SessionGraphResolver.MatchRace(weekend, meetings, sessions);
        Assert.Equal(9858, match.Value!.SessionKey);
    }

    [Fact]
    public void Ambiguous_equal_candidates_use_circuit_or_return_no_match()
    {
        var start = new DateTimeOffset(2025, 6, 1, 13, 0, 0, TimeSpan.Zero);
        var weekend = Weekend(9, "Spain", "Barcelona", start, new DateOnly(2025, 6, 1), false);
        var meetings = new[]
        {
            new OpenF1Meeting(1, "Spanish Grand Prix", 2025, "Spain", "Barcelona", "Catalunya", start, start.AddHours(2), false),
            new OpenF1Meeting(2, "Other Grand Prix", 2025, "Spain", "Madrid", "Madrid", start, start.AddHours(2), false)
        };
        var sessions = new[]
        {
            Session(10, 1, "Race", "Race", start, start.AddHours(2), "Spain", "Barcelona", "Catalunya"),
            Session(11, 2, "Race", "Race", start, start.AddHours(2), "Spain", "Madrid", "Madrid")
        };
        var tied = SessionGraphResolver.MatchRace(weekend, meetings, sessions);
        Assert.Equal(10, tied.Value!.SessionKey);

        var unknown = weekend with { City = "Nowhere", CircuitName = "Unknown", Country = "Spain" };
        var ambiguous = SessionGraphResolver.MatchRace(unknown, meetings, sessions);
        Assert.Equal(SessionGraphStatus.NoSession, ambiguous.Status);
    }

    [Fact]
    public void Driver_matches_by_acronym_then_normalised_name()
    {
        var drivers = Drivers();
        var byAcronym = SessionGraphResolver.MatchDriver("VER", "Max Verstappen", drivers);
        Assert.Equal(1, byAcronym!.DriverNumber);

        var accented = SessionGraphResolver.MatchDriver(null, "Nico Hülkenberg", drivers);
        Assert.Equal(27, accented!.DriverNumber);
    }

    [Fact]
    public void Missing_or_ambiguous_driver_is_not_guessed()
    {
        Assert.Null(SessionGraphResolver.MatchDriver("ZZZ", "Nobody Real", Drivers()));

        var duplicates = Drivers().Concat(
        [
            Driver(99, "VER", "Other Verstappen", "Other", "Verstappen", "Red Bull Racing", "3671C6")
        ]).ToList();
        Assert.Null(SessionGraphResolver.MatchDriver("VER", "Someone Else", duplicates));
    }

    [Fact]
    public void Profile_car_number_is_ignored_when_session_number_differs()
    {
        var page = new DriverPage("max_verstappen", "Max Verstappen", 3, "Netherlands", null, "VER", "red_bull", "Red Bull Racing", [], null);
        var matched = SessionGraphResolver.MatchDriver(page.ShortName, page.DriverName, Drivers());
        Assert.Equal(1, matched!.DriverNumber);
        Assert.NotEqual(page.CarNumber, matched.DriverNumber);
    }

    [Fact]
    public void Acronym_with_one_shared_name_part_is_accepted_when_unique()
    {
        var drivers = new[]
        {
            Driver(12, "ANT", "Kimi ANTONELLI", "Kimi", "Antonelli", "Mercedes", "27F4D2")
        };
        var matched = SessionGraphResolver.MatchDriver("ANT", "Andrea Kimi Antonelli", drivers);
        Assert.Equal(12, matched!.DriverNumber);
    }

    [Fact]
    public async Task Seasons_before_2023_make_no_openf1_requests()
    {
        var handler = new StubHttpMessageHandler(_ => Json(HttpStatusCode.OK, "[]"));
        var service = CreateService(handler, Now);
        var result = await service.ResolveWeekendAsync(2022, Driver(), 1, Weekend(1, "Bahrain", "Sakhir", Now, new DateOnly(2022, 3, 20), false));
        Assert.Equal(SessionGraphStatus.UnsupportedSeason, result.Status);
        Assert.Empty(handler.Requests);
    }

    [Fact]
    public async Task Future_and_live_sessions_do_not_fetch_graph_payloads()
    {
        var liveNow = new DateTimeOffset(2025, 3, 23, 7, 10, 0, TimeSpan.Zero);
        var handler = RecordingSeasonHandler();
        var service = CreateService(handler, liveNow);
        var weekend = Weekend(2, "China", "Shanghai", new DateTimeOffset(2025, 3, 23, 7, 0, 0, TimeSpan.Zero), new DateOnly(2025, 3, 23), true);
        var resolved = await service.ResolveWeekendAsync(2025, Driver(), 2, weekend);
        Assert.Equal(SessionGraphStatus.Ok, resolved.Status);

        var live = await service.LoadChartAsync(resolved.Value!, "Race", SessionChartKind.LapTimes, null, false);
        Assert.Equal(SessionGraphStatus.Live, live.Status);
        Assert.DoesNotContain(handler.Requests, request => request.RequestUri!.AbsolutePath.Contains("/laps", StringComparison.Ordinal));

        var futureNow = new DateTimeOffset(2025, 3, 23, 6, 0, 0, TimeSpan.Zero);
        var futureHandler = RecordingSeasonHandler();
        var futureService = CreateService(futureHandler, futureNow);
        var futureResolved = await futureService.ResolveWeekendAsync(2025, Driver(), 2, weekend);
        var future = await futureService.LoadChartAsync(futureResolved.Value!, "Race", SessionChartKind.LapTimes, null, false);
        Assert.Equal(SessionGraphStatus.Upcoming, future.Status);
        Assert.DoesNotContain(futureHandler.Requests, request => request.RequestUri!.AbsolutePath.Contains("/laps", StringComparison.Ordinal));
    }

    [Fact]
    public async Task Not_found_no_results_and_empty_array_are_empty_not_errors()
    {
        var missing = Client(StubHttpMessageHandler.Json(HttpStatusCode.NotFound, """{"detail":"No results found."}"""));
        var empty = await missing.GetLapsAsync(9998, 1);
        Assert.Equal(SessionGraphFetchStatus.Empty, empty.Status);

        var blank = Client(StubHttpMessageHandler.Json(HttpStatusCode.OK, "[]"));
        var blankResult = await blank.GetLapsAsync(9998, 1);
        Assert.Equal(SessionGraphFetchStatus.Empty, blankResult.Status);
    }

    [Fact]
    public async Task Rate_limit_retries_once_then_server_timeout_and_malformed_json_are_errors()
    {
        var attempts = 0;
        var retryClock = new MutableClock(Now);
        var retryDelay = new ImmediateDelay(retryClock);
        var limiter = new OpenF1RequestLimiter(retryClock, retryDelay);
        var retryHandler = new StubHttpMessageHandler(_ =>
        {
            attempts++;
            if (attempts == 1)
            {
                var limited = new HttpResponseMessage((HttpStatusCode)429)
                {
                    Content = new StringContent("{}", Encoding.UTF8, "application/json")
                };
                limited.Headers.TryAddWithoutValidation("Retry-After", "0");
                return limited;
            }

            return Json(HttpStatusCode.OK, """[{ "driver_number": 1, "lap_number": 1, "lap_duration": 90.1, "is_pit_out_lap": false }]""");
        });
        var retryClient = new OpenF1SessionGraphClient(new HttpClient(retryHandler) { BaseAddress = new Uri("https://api.openf1.org/") }, limiter, retryDelay);
        var retried = await retryClient.GetLapsAsync(9998, 1);
        Assert.Equal(SessionGraphFetchStatus.Ok, retried.Status);
        Assert.Equal(2, attempts);

        var alwaysLimited = 0;
        var failHandler = new StubHttpMessageHandler(_ =>
        {
            alwaysLimited++;
            return new HttpResponseMessage((HttpStatusCode)429) { Content = new StringContent("{}", Encoding.UTF8, "application/json") };
        });
        var failClock = new MutableClock(Now);
        var failDelay = new ImmediateDelay(failClock);
        var failClient = new OpenF1SessionGraphClient(new HttpClient(failHandler) { BaseAddress = new Uri("https://api.openf1.org/") }, new OpenF1RequestLimiter(failClock, failDelay), failDelay);
        var failed = await failClient.GetLapsAsync(9998, 1);
        Assert.Equal(SessionGraphFetchStatus.RateLimited, failed.Status);
        Assert.Equal(2, alwaysLimited);

        var server = Client(StubHttpMessageHandler.Json(HttpStatusCode.InternalServerError, "{}"));
        Assert.Equal(SessionGraphFetchStatus.Error, (await server.GetLapsAsync(9998, 1)).Status);

        var malformed = Client(StubHttpMessageHandler.Json(HttpStatusCode.OK, "{"));
        Assert.Equal(SessionGraphFetchStatus.Error, (await malformed.GetLapsAsync(9998, 1)).Status);

        var timeoutHandler = new StubHttpMessageHandler(_ => throw new TaskCanceledException("timeout"));
        var timeoutClient = Client(timeoutHandler);
        Assert.Equal(SessionGraphFetchStatus.Timeout, (await timeoutClient.GetLapsAsync(9998, 1)).Status);
    }

    [Fact]
    public void Pit_lane_duration_prefers_lane_duration_and_falls_back_to_pit_duration()
    {
        Assert.Equal(22.4, SessionGraphResolver.PitLaneSeconds(new OpenF1PitStop(1, 13, null, 22.4, 30, 2.2)));
        Assert.Equal(21.1, SessionGraphResolver.PitLaneSeconds(new OpenF1PitStop(1, 13, null, null, 21.1, 2.2)));
        Assert.Null(SessionGraphResolver.PitLaneSeconds(new OpenF1PitStop(1, 13, null, null, null, 2.2)));
    }

    [Fact]
    public async Task Cache_hits_recent_expiry_empty_expiry_eviction_and_skips_errors()
    {
        var clock = new MutableClock(Now);
        var cache = new SessionGraphCache(clock);
        cache.Set("session-graph:v1:laps:1:1", new[] { 1 }, SessionGraphCache.HistoricalTtl, 16);
        Assert.True(cache.TryGet("session-graph:v1:laps:1:1", out int[]? hit));
        Assert.Equal([1], hit!);

        cache.Set("recent", new[] { 2 }, SessionGraphCache.RecentTtl, 16);
        clock.UtcNow = Now.AddMinutes(11);
        Assert.False(cache.TryGet("recent", out int[]? _));

        cache.Set("empty", Array.Empty<int>(), SessionGraphCache.EmptyTtl, 8);
        clock.UtcNow = Now.AddMinutes(14);
        Assert.False(cache.TryGet("empty", out int[]? _));

        clock.UtcNow = Now;
        for (var i = 0; i < 41; i++)
        {
            cache.Set($"k{i}", new[] { i }, SessionGraphCache.HistoricalTtl, 16);
        }

        Assert.False(cache.TryGet("k0", out int[]? _));
        Assert.True(cache.TryGet("k40", out int[]? _));

        var calls = 0;
        var handler = new StubHttpMessageHandler(request =>
        {
            calls++;
            if (request.RequestUri!.AbsolutePath.Contains("/laps", StringComparison.Ordinal))
            {
                return Json(HttpStatusCode.InternalServerError, "{}");
            }

            return SeasonResponse(request);
        });
        var service = CreateService(handler, Now, cache);
        var resolved = await service.ResolveWeekendAsync(2025, Driver(), 2, Weekend(2, "China", "Shanghai", new DateTimeOffset(2025, 3, 23, 7, 0, 0, TimeSpan.Zero), new DateOnly(2025, 3, 23), true));
        var first = await service.LoadChartAsync(resolved.Value!, "Race", SessionChartKind.LapTimes, null, false);
        var second = await service.LoadChartAsync(resolved.Value!, "Race", SessionChartKind.LapTimes, null, false);
        Assert.Equal(SessionGraphStatus.Failed, first.Status);
        Assert.Equal(SessionGraphStatus.Failed, second.Status);
        Assert.True(calls >= 2);
    }

    [Fact]
    public async Task Concurrent_duplicate_requests_share_one_http_call()
    {
        var started = new TaskCompletionSource();
        var release = new TaskCompletionSource();
        var calls = 0;
        var handler = new AsyncStubHandler(async request =>
        {
            if (request.RequestUri!.AbsolutePath.Contains("/laps", StringComparison.Ordinal))
            {
                Interlocked.Increment(ref calls);
                started.TrySetResult();
                await release.Task;
                return Json(HttpStatusCode.OK, """[{ "driver_number": 1, "lap_number": 1, "lap_duration": 91.2, "is_pit_out_lap": false }]""");
            }

            return SeasonResponse(request);
        });
        var service = CreateService(handler, Now);
        var resolved = await service.ResolveWeekendAsync(2025, Driver(), 2, Weekend(2, "China", "Shanghai", new DateTimeOffset(2025, 3, 23, 7, 0, 0, TimeSpan.Zero), new DateOnly(2025, 3, 23), true));
        var first = service.LoadChartAsync(resolved.Value!, "Race", SessionChartKind.LapTimes, null, false);
        await started.Task;
        var second = service.LoadChartAsync(resolved.Value!, "Race", SessionChartKind.LapTimes, null, false);
        release.TrySetResult();
        await Task.WhenAll(first, second);
        Assert.Equal(1, calls);
        Assert.Equal(SessionGraphStatus.Ok, (await first).Status);
        Assert.Equal(SessionGraphStatus.Ok, (await second).Status);
    }

    [Fact]
    public async Task Limiter_spaces_requests_and_drops_cancelled_queue_items()
    {
        var clock = new MutableClock(Now);
        var delay = new RecordingDelay(clock);
        var limiter = new OpenF1RequestLimiter(clock, delay);
        var first = limiter.EnqueueAsync(_ => Task.FromResult(1), OpenF1RequestPriority.Graph, CancellationToken.None);
        var second = limiter.EnqueueAsync(_ => Task.FromResult(2), OpenF1RequestPriority.Graph, CancellationToken.None);
        Assert.Equal(1, await first);
        Assert.Equal(2, await second);
        Assert.Contains(delay.Delays, item => item >= TimeSpan.FromMilliseconds(500));

        using var cts = new CancellationTokenSource();
        var gate = new TaskCompletionSource();
        var blocker = limiter.EnqueueAsync(async _ =>
        {
            await gate.Task;
            return 0;
        }, OpenF1RequestPriority.Graph, CancellationToken.None);
        var cancelled = limiter.EnqueueAsync(_ => Task.FromResult(3), OpenF1RequestPriority.Headshot, cts.Token);
        cts.Cancel();
        gate.TrySetResult();
        await blocker;
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => cancelled);
    }

    [Fact]
    public void Sprint_shootout_is_treated_as_sprint_qualifying()
    {
        var sessions = new[]
        {
            Session(1, 50, "Race", "Race", Now, Now.AddHours(2), "Qatar", "Lusail", "Lusail"),
            Session(2, 50, "Sprint Shootout", "Qualifying", Now.AddDays(-1), Now.AddDays(-1).AddHours(1), "Qatar", "Lusail", "Lusail"),
            Session(3, 50, "Sprint", "Race", Now.AddHours(-20), Now.AddHours(-19), "Qatar", "Lusail", "Lusail"),
            Session(4, 50, "Qualifying", "Qualifying", Now.AddHours(-10), Now.AddHours(-9), "Qatar", "Lusail", "Lusail")
        };
        var names = SessionGraphResolver.WeekendSessions(50, sessions, true).Select(item => item.DisplayName).ToArray();
        Assert.Equal(["Race", "Qualifying", "Sprint", "Sprint qualifying"], names);
    }

    [Fact]
    public void Stint_intervals_touch_without_overlap_and_unknown_compounds_stay_named()
    {
        Assert.Equal((0d, 15d), SessionGraphResolver.StintPlotInterval(1, 15, 56));
        Assert.Equal((15d, 56d), SessionGraphResolver.StintPlotInterval(16, 56, 56));
        Assert.Equal("Unknown", SessionGraphResolver.CompoundName("TEST"));
        Assert.Equal("#8b95a7", SessionGraphResolver.CompoundColour("unknown"));
        Assert.Equal((0d, 20d), SessionGraphResolver.StintPlotInterval(1, null, 20));
        Assert.Null(SessionGraphResolver.StintPlotInterval(1, null, null));
    }

    [Fact]
    public async Task Slow_laps_pit_flags_and_missing_durations_are_prepared_for_the_chart()
    {
        Assert.True(SessionGraphResolver.IsSlowLap(110, 100));
        Assert.False(SessionGraphResolver.IsSlowLap(106, 100));
        var handler = new StubHttpMessageHandler(request =>
        {
            var path = request.RequestUri?.PathAndQuery ?? string.Empty;
            if (path.Contains("/v1/laps", StringComparison.Ordinal))
            {
                return Json(HttpStatusCode.OK, """
                    [
                      { "driver_number": 1, "lap_number": 1, "lap_duration": 100, "is_pit_out_lap": false },
                      { "driver_number": 1, "lap_number": 2, "lap_duration": null, "is_pit_out_lap": true },
                      { "driver_number": 1, "lap_number": 3, "lap_duration": 120, "is_pit_out_lap": false }
                    ]
                    """);
            }

            if (path.Contains("/v1/pit", StringComparison.Ordinal))
            {
                return Json(HttpStatusCode.OK, """[{ "driver_number": 1, "lap_number": 2, "lane_duration": 22, "stop_duration": 2.1 }]""");
            }

            return SeasonResponse(request);
        });
        var service = CreateService(handler, Now);
        var resolved = await service.ResolveWeekendAsync(2025, Driver(), 2, Weekend(2, "China", "Shanghai", new DateTimeOffset(2025, 3, 23, 7, 0, 0, TimeSpan.Zero), new DateOnly(2025, 3, 23), true));
        var chart = await service.LoadChartAsync(resolved.Value!, "Race", SessionChartKind.LapTimes, null, true);
        var series = chart.Data!.LapSeries[0];
        Assert.Null(series.Laps[1].LapDuration);
        Assert.True(series.Laps[1].PitOut);
        Assert.True(series.Laps[1].PitIn);
        Assert.True(series.Laps[2].HiddenSlow);
        Assert.Equal(1, series.HiddenSlowLaps);
        Assert.Equal(2, series.Laps.Count(lap => lap.LapDuration is not null));
    }

    [Fact]
    public void Multiple_pit_stops_keep_lane_and_stationary_times()
    {
        var stops = new[]
        {
            new OpenF1PitStop(1, 13, null, 22.4, 30, 2.2),
            new OpenF1PitStop(1, 34, null, null, 21.8, 2.4)
        };
        Assert.Equal(22.4, SessionGraphResolver.PitLaneSeconds(stops[0]));
        Assert.Equal(21.8, SessionGraphResolver.PitLaneSeconds(stops[1]));
        Assert.Equal(2.2, stops[0].StopDuration);
        Assert.Equal(2, stops.Length);
    }

    private static SessionGraphService CreateService(HttpMessageHandler handler, DateTimeOffset now, SessionGraphCache? cache = null)
    {
        var clock = new MutableClock(now);
        var delay = new ImmediateDelay(clock);
        var limiter = new OpenF1RequestLimiter(clock, delay);
        var client = new OpenF1SessionGraphClient(new HttpClient(handler) { BaseAddress = new Uri("https://api.openf1.org/") }, limiter, delay);
        return new SessionGraphService(client, cache ?? new SessionGraphCache(clock), clock);
    }

    private static OpenF1SessionGraphClient Client(HttpMessageHandler handler)
    {
        var clock = new MutableClock(Now);
        var delay = new ImmediateDelay(clock);
        return new OpenF1SessionGraphClient(
            new HttpClient(handler) { BaseAddress = new Uri("https://api.openf1.org/") },
            new OpenF1RequestLimiter(clock, delay),
            delay);
    }

    private static StubHttpMessageHandler RecordingSeasonHandler() => new(SeasonResponse);

    private static HttpResponseMessage SeasonResponse(HttpRequestMessage request)
    {
        var path = request.RequestUri?.PathAndQuery ?? string.Empty;
        if (path.Contains("/v1/meetings", StringComparison.Ordinal))
        {
            return Json(HttpStatusCode.OK, MeetingsJson);
        }

        if (path.Contains("/v1/sessions", StringComparison.Ordinal))
        {
            return Json(HttpStatusCode.OK, SessionsJson);
        }

        if (path.Contains("/v1/drivers", StringComparison.Ordinal))
        {
            return Json(HttpStatusCode.OK, DriversJson);
        }

        if (path.Contains("/v1/laps", StringComparison.Ordinal))
        {
            return Json(HttpStatusCode.OK, """[{ "driver_number": 1, "lap_number": 1, "lap_duration": 102.7, "is_pit_out_lap": false, "duration_sector_1": 29.8, "duration_sector_2": 30.5, "duration_sector_3": 42.4 }]""");
        }

        if (path.Contains("/v1/stints", StringComparison.Ordinal))
        {
            return Json(HttpStatusCode.OK, """[{ "driver_number": 1, "stint_number": 1, "lap_start": 1, "lap_end": 56, "compound": "MEDIUM", "tyre_age_at_start": 0 }]""");
        }

        if (path.Contains("/v1/pit", StringComparison.Ordinal))
        {
            return Json(HttpStatusCode.OK, """[{ "driver_number": 1, "lap_number": 13, "lane_duration": 22.4, "pit_duration": 22.4, "stop_duration": 2.2 }]""");
        }

        return Json(HttpStatusCode.NotFound, """{"detail":"No results found."}""");
    }

    private static DriverPage Driver() =>
        new("max_verstappen", "Max Verstappen", 3, "Netherlands", null, "VER", "red_bull", "Red Bull Racing", [], null);

    private static RaceWeekend Weekend(int round, string country, string city, DateTimeOffset? start, DateOnly? date, bool sprint) =>
        new(round, "race", "Race", "circuit", city + " Circuit", country, city, start, date, sprint, null, null, null, []);

    private static IReadOnlyList<OpenF1Meeting> Meetings() =>
    [
        new(1254, "Australian Grand Prix", 2025, "Australia", "Melbourne", "Melbourne", new DateTimeOffset(2025, 3, 14, 1, 30, 0, TimeSpan.Zero), new DateTimeOffset(2025, 3, 16, 6, 0, 0, TimeSpan.Zero), false),
        new(1255, "Chinese Grand Prix", 2025, "China", "Shanghai", "Shanghai", new DateTimeOffset(2025, 3, 21, 3, 30, 0, TimeSpan.Zero), new DateTimeOffset(2025, 3, 23, 9, 0, 0, TimeSpan.Zero), false)
    ];

    private static IReadOnlyList<OpenF1Session> Sessions() =>
    [
        Session(9693, 1254, "Race", "Race", new DateTimeOffset(2025, 3, 16, 4, 0, 0, TimeSpan.Zero), new DateTimeOffset(2025, 3, 16, 6, 0, 0, TimeSpan.Zero), "Australia", "Melbourne", "Melbourne"),
        Session(9688, 1254, "Qualifying", "Qualifying", new DateTimeOffset(2025, 3, 15, 5, 0, 0, TimeSpan.Zero), new DateTimeOffset(2025, 3, 15, 6, 0, 0, TimeSpan.Zero), "Australia", "Melbourne", "Melbourne"),
        Session(9998, 1255, "Race", "Race", new DateTimeOffset(2025, 3, 23, 7, 0, 0, TimeSpan.Zero), new DateTimeOffset(2025, 3, 23, 9, 0, 0, TimeSpan.Zero), "China", "Shanghai", "Shanghai"),
        Session(9994, 1255, "Qualifying", "Qualifying", new DateTimeOffset(2025, 3, 22, 7, 0, 0, TimeSpan.Zero), new DateTimeOffset(2025, 3, 22, 8, 0, 0, TimeSpan.Zero), "China", "Shanghai", "Shanghai"),
        Session(9993, 1255, "Sprint", "Race", new DateTimeOffset(2025, 3, 22, 3, 0, 0, TimeSpan.Zero), new DateTimeOffset(2025, 3, 22, 4, 0, 0, TimeSpan.Zero), "China", "Shanghai", "Shanghai"),
        Session(9989, 1255, "Sprint Qualifying", "Qualifying", new DateTimeOffset(2025, 3, 21, 7, 30, 0, TimeSpan.Zero), new DateTimeOffset(2025, 3, 21, 8, 14, 0, TimeSpan.Zero), "China", "Shanghai", "Shanghai"),
        Session(9988, 1255, "Practice 1", "Practice", new DateTimeOffset(2025, 3, 21, 3, 30, 0, TimeSpan.Zero), new DateTimeOffset(2025, 3, 21, 4, 30, 0, TimeSpan.Zero), "China", "Shanghai", "Shanghai")
    ];

    private static IReadOnlyList<OpenF1Driver> Drivers() =>
    [
        Driver(1, "VER", "Max VERSTAPPEN", "Max", "Verstappen", "Red Bull Racing", "3671C6"),
        Driver(27, "HUL", "Nico HULKENBERG", "Nico", "Hulkenberg", "Kick Sauber", "52E252"),
        Driver(4, "NOR", "Lando NORRIS", "Lando", "Norris", "McLaren", "FF8000")
    ];

    private static OpenF1Session Session(int key, int meeting, string name, string type, DateTimeOffset start, DateTimeOffset end, string country, string location, string circuit) =>
        new(key, meeting, name, type, 2025, start, end, country, location, circuit, false);

    private static OpenF1Driver Driver(int number, string acronym, string full, string first, string last, string team, string colour) =>
        new(9998, number, acronym, full, first, last, team, colour);

    private static HttpResponseMessage Json(HttpStatusCode status, string json) =>
        new(status) { Content = new StringContent(json, Encoding.UTF8, "application/json") };

    private const string MeetingsJson = """
        [
          { "meeting_key": 1254, "meeting_name": "Australian Grand Prix", "year": 2025, "country_name": "Australia", "location": "Melbourne", "circuit_short_name": "Melbourne", "date_start": "2025-03-14T01:30:00+00:00", "date_end": "2025-03-16T06:00:00+00:00", "is_cancelled": false },
          { "meeting_key": 1255, "meeting_name": "Chinese Grand Prix", "year": 2025, "country_name": "China", "location": "Shanghai", "circuit_short_name": "Shanghai", "date_start": "2025-03-21T03:30:00+00:00", "date_end": "2025-03-23T09:00:00+00:00", "is_cancelled": false }
        ]
        """;

    private const string SessionsJson = """
        [
          { "session_key": 9693, "meeting_key": 1254, "session_name": "Race", "session_type": "Race", "year": 2025, "date_start": "2025-03-16T04:00:00+00:00", "date_end": "2025-03-16T06:00:00+00:00", "country_name": "Australia", "location": "Melbourne", "circuit_short_name": "Melbourne", "is_cancelled": false },
          { "session_key": 9688, "meeting_key": 1254, "session_name": "Qualifying", "session_type": "Qualifying", "year": 2025, "date_start": "2025-03-15T05:00:00+00:00", "date_end": "2025-03-15T06:00:00+00:00", "country_name": "Australia", "location": "Melbourne", "circuit_short_name": "Melbourne", "is_cancelled": false },
          { "session_key": 9998, "meeting_key": 1255, "session_name": "Race", "session_type": "Race", "year": 2025, "date_start": "2025-03-23T07:00:00+00:00", "date_end": "2025-03-23T09:00:00+00:00", "country_name": "China", "location": "Shanghai", "circuit_short_name": "Shanghai", "is_cancelled": false },
          { "session_key": 9994, "meeting_key": 1255, "session_name": "Qualifying", "session_type": "Qualifying", "year": 2025, "date_start": "2025-03-22T07:00:00+00:00", "date_end": "2025-03-22T08:00:00+00:00", "country_name": "China", "location": "Shanghai", "circuit_short_name": "Shanghai", "is_cancelled": false },
          { "session_key": 9993, "meeting_key": 1255, "session_name": "Sprint", "session_type": "Race", "year": 2025, "date_start": "2025-03-22T03:00:00+00:00", "date_end": "2025-03-22T04:00:00+00:00", "country_name": "China", "location": "Shanghai", "circuit_short_name": "Shanghai", "is_cancelled": false },
          { "session_key": 9989, "meeting_key": 1255, "session_name": "Sprint Qualifying", "session_type": "Qualifying", "year": 2025, "date_start": "2025-03-21T07:30:00+00:00", "date_end": "2025-03-21T08:14:00+00:00", "country_name": "China", "location": "Shanghai", "circuit_short_name": "Shanghai", "is_cancelled": false }
        ]
        """;

    private const string DriversJson = """
        [
          { "session_key": 9998, "driver_number": 1, "name_acronym": "VER", "full_name": "Max VERSTAPPEN", "first_name": "Max", "last_name": "Verstappen", "team_name": "Red Bull Racing", "team_colour": "3671C6" },
          { "session_key": 9998, "driver_number": 4, "name_acronym": "NOR", "full_name": "Lando NORRIS", "first_name": "Lando", "last_name": "Norris", "team_name": "McLaren", "team_colour": "FF8000" }
        ]
        """;

    private sealed class FixedClock(DateTimeOffset now) : IClock
    {
        public DateTimeOffset UtcNow => now;
    }

    private sealed class MutableClock(DateTimeOffset now) : IClock
    {
        public DateTimeOffset UtcNow { get; set; } = now;
    }

    private sealed class ImmediateDelay(MutableClock clock) : IDelay
    {
        public Task DelayAsync(TimeSpan delay, CancellationToken cancellationToken = default)
        {
            clock.UtcNow += delay;
            return Task.CompletedTask;
        }
    }

    private sealed class RecordingDelay(MutableClock clock) : IDelay
    {
        public List<TimeSpan> Delays { get; } = [];

        public Task DelayAsync(TimeSpan delay, CancellationToken cancellationToken = default)
        {
            Delays.Add(delay);
            clock.UtcNow += delay;
            return Task.CompletedTask;
        }
    }

    private sealed class AsyncStubHandler(Func<HttpRequestMessage, Task<HttpResponseMessage>> respond) : HttpMessageHandler
    {
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken) =>
            respond(request);
    }
}
