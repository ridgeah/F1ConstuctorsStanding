using System.Collections.Concurrent;

namespace F1Constructors.Core;

public sealed class SessionGraphService : ISessionGraphService
{
    private readonly ISessionGraphClient _client;
    private readonly SessionGraphCache _cache;
    private readonly IClock _clock;
    private readonly ConcurrentDictionary<string, Lazy<Task<object?>>> _inflight = new(StringComparer.Ordinal);

    public SessionGraphService(
        ISessionGraphClient client,
        SessionGraphCache cache,
        IClock clock,
        OpenF1RequestLimiter? limiter = null)
    {
        _client = client;
        _cache = cache;
        _clock = clock;
        if (limiter is not null)
        {
            limiter.WaitingChanged += () =>
            {
                IsWaitingForRateLimit = limiter.IsWaiting;
                WaitingChanged?.Invoke();
            };
        }
    }

    public event Action? WaitingChanged;

    public bool IsWaitingForRateLimit { get; private set; }

    public async Task<SessionGraphOutcome<SessionWeekendContext>> ResolveWeekendAsync(
        int season,
        DriverPage driver,
        int round,
        RaceWeekend weekend,
        CancellationToken cancellationToken = default)
    {
        if (season < 2023)
        {
            return new SessionGraphOutcome<SessionWeekendContext>(SessionGraphStatus.UnsupportedSeason, null);
        }

        if (weekend.Round != round)
        {
            return new SessionGraphOutcome<SessionWeekendContext>(SessionGraphStatus.NoCalendarMatch, null);
        }

        var meetings = await CachedAsync(
            $"session-graph:v1:meetings:{season}",
            SessionGraphCache.HistoricalTtl,
            20_000,
            ct => _client.GetMeetingsAsync(season, ct),
            cancellationToken).ConfigureAwait(false);
        if (meetings.Status is SessionGraphFetchStatus.Error or SessionGraphFetchStatus.Timeout or SessionGraphFetchStatus.RateLimited or SessionGraphFetchStatus.Unauthorised)
        {
            return FailWeekend(meetings.Status);
        }

        var sessions = await CachedAsync(
            $"session-graph:v1:sessions:{season}",
            SessionGraphCache.HistoricalTtl,
            50_000,
            ct => _client.GetSessionsAsync(season, ct),
            cancellationToken).ConfigureAwait(false);
        if (sessions.Status is SessionGraphFetchStatus.Error or SessionGraphFetchStatus.Timeout or SessionGraphFetchStatus.RateLimited or SessionGraphFetchStatus.Unauthorised)
        {
            return FailWeekend(sessions.Status);
        }

        var match = SessionGraphResolver.MatchRace(weekend, meetings.Value ?? [], sessions.Value ?? []);
        if (match.Status != SessionGraphStatus.Ok || match.Value is null)
        {
            return new SessionGraphOutcome<SessionWeekendContext>(SessionGraphStatus.NoSession, null, "No session data is available for this race.");
        }

        var choices = SessionGraphResolver.WeekendSessions(match.Value.MeetingKey, sessions.Value ?? [], weekend.HasSprint, _clock.UtcNow);
        var context = new SessionWeekendContext(season, driver, round, weekend, match.Value, choices);
        return new SessionGraphOutcome<SessionWeekendContext>(SessionGraphStatus.Ok, context);
    }

    public async Task<SessionChartResult> LoadChartAsync(
        SessionWeekendContext weekend,
        string sessionDisplayName,
        SessionChartKind chart,
        int? comparisonDriverNumber,
        bool hideSlowLaps,
        CancellationToken cancellationToken = default)
    {
        var choice = weekend.Sessions.FirstOrDefault(item =>
            string.Equals(item.DisplayName, sessionDisplayName, StringComparison.OrdinalIgnoreCase));
        if (choice is null)
        {
            return new SessionChartResult(SessionGraphStatus.NoSession, null, "No session data is available for this race.");
        }

        var availability = SessionGraphResolver.SessionAvailability(choice.Session, _clock.UtcNow);
        if (availability == SessionGraphStatus.Upcoming)
        {
            return new SessionChartResult(SessionGraphStatus.Upcoming, null, "This session has not finished yet.");
        }

        if (availability == SessionGraphStatus.Live)
        {
            return new SessionChartResult(SessionGraphStatus.Live, null, "Session data will be available shortly after the session ends.");
        }

        var driversFetch = await CachedAsync(
            $"session-graph:v1:drivers:{choice.Session.SessionKey}",
            TtlFor(choice.Session),
            8_000,
            ct => _client.GetDriversAsync(choice.Session.SessionKey, ct),
            cancellationToken).ConfigureAwait(false);
        if (IsHardFailure(driversFetch.Status))
        {
            return FailChart(driversFetch.Status);
        }

        var sessionDrivers = (driversFetch.Value ?? [])
            .Select(ToOption)
            .OrderBy(item => item.Acronym, StringComparer.OrdinalIgnoreCase)
            .ToList();
        var matched = SessionGraphResolver.MatchDriver(weekend.Driver.ShortName, weekend.Driver.DriverName, driversFetch.Value ?? []);
        if (matched is null)
        {
            return new SessionChartResult(
                SessionGraphStatus.DriverMissing,
                null,
                $"{weekend.Driver.DriverName} did not take part in this session, or OpenF1 has no data for this driver.",
                sessionDrivers);
        }

        var current = ToOption(matched);
        SessionDriverOption? comparison = null;
        if (comparisonDriverNumber is int other && other != current.DriverNumber)
        {
            comparison = sessionDrivers.FirstOrDefault(item => item.DriverNumber == other);
        }

        var displayed = comparison is null ? new[] { current } : [current, comparison];
        var ttl = TtlFor(choice.Session);

        var lapsByDriver = new Dictionary<int, IReadOnlyList<OpenF1Lap>>();
        var pitsByDriver = new Dictionary<int, IReadOnlyList<OpenF1PitStop>>();
        var stintsByDriver = new Dictionary<int, IReadOnlyList<OpenF1Stint>>();
        var pitFailed = false;
        var stintFailed = false;

        IReadOnlyList<OpenF1Stint> sessionStints = [];
        IReadOnlyList<OpenF1PitStop> sessionPits = [];
        if (chart is SessionChartKind.TyreStrategy or SessionChartKind.PitStops)
        {
            if (chart == SessionChartKind.TyreStrategy)
            {
                var stints = await CachedAsync(
                    $"session-graph:v1:stints:{choice.Session.SessionKey}",
                    ttl,
                    8_000,
                    ct => _client.GetStintsAsync(choice.Session.SessionKey, null, ct),
                    cancellationToken).ConfigureAwait(false);
                if (IsHardFailure(stints.Status))
                {
                    return FailChart(stints.Status, sessionDrivers, current);
                }

                sessionStints = stints.Value ?? [];
            }

            if (chart == SessionChartKind.PitStops)
            {
                var pits = await CachedAsync(
                    $"session-graph:v1:pit:{choice.Session.SessionKey}",
                    ttl,
                    8_000,
                    ct => _client.GetPitStopsAsync(choice.Session.SessionKey, null, ct),
                    cancellationToken).ConfigureAwait(false);
                if (IsHardFailure(pits.Status))
                {
                    return FailChart(pits.Status, sessionDrivers, current);
                }

                sessionPits = pits.Value ?? [];
            }
        }

        foreach (var driver in displayed)
        {
            if (chart is SessionChartKind.LapTimes or SessionChartKind.TyreStrategy)
            {
                var laps = await CachedAsync(
                    $"session-graph:v1:laps:{choice.Session.SessionKey}:{driver.DriverNumber}",
                    ttl,
                    30_000,
                    ct => _client.GetLapsAsync(choice.Session.SessionKey, driver.DriverNumber, ct),
                    cancellationToken).ConfigureAwait(false);
                if (chart == SessionChartKind.LapTimes && IsHardFailure(laps.Status))
                {
                    return FailChart(laps.Status, sessionDrivers, current);
                }

                lapsByDriver[driver.DriverNumber] = laps.Value ?? [];
            }

            if (chart == SessionChartKind.TyreStrategy)
            {
                stintsByDriver[driver.DriverNumber] = sessionStints.Where(item => item.DriverNumber == driver.DriverNumber).ToList();
            }
            else
            {
                var stints = await CachedAsync(
                    $"session-graph:v1:stints:{choice.Session.SessionKey}:{driver.DriverNumber}",
                    ttl,
                    4_000,
                    ct => _client.GetStintsAsync(choice.Session.SessionKey, driver.DriverNumber, ct),
                    cancellationToken).ConfigureAwait(false);
                if (IsHardFailure(stints.Status))
                {
                    stintFailed = true;
                    stintsByDriver[driver.DriverNumber] = [];
                }
                else
                {
                    stintsByDriver[driver.DriverNumber] = stints.Value ?? [];
                }
            }

            if (chart == SessionChartKind.PitStops)
            {
                pitsByDriver[driver.DriverNumber] = sessionPits.Where(item => item.DriverNumber == driver.DriverNumber).ToList();
            }
            else
            {
                var pits = await CachedAsync(
                    $"session-graph:v1:pit:{choice.Session.SessionKey}:{driver.DriverNumber}",
                    ttl,
                    4_000,
                    ct => _client.GetPitStopsAsync(choice.Session.SessionKey, driver.DriverNumber, ct),
                    cancellationToken).ConfigureAwait(false);
                if (IsHardFailure(pits.Status))
                {
                    pitFailed = true;
                    pitsByDriver[driver.DriverNumber] = [];
                }
                else
                {
                    pitsByDriver[driver.DriverNumber] = pits.Value ?? [];
                }
            }
        }

        if (chart == SessionChartKind.LapTimes && displayed.All(driver => (lapsByDriver.GetValueOrDefault(driver.DriverNumber) ?? []).Count == 0))
        {
            return new SessionChartResult(SessionGraphStatus.Empty, null, "No lap times are available for this driver in this session.", sessionDrivers, current);
        }

        var lapSeries = displayed.Select(driver => BuildLapSeries(
            driver,
            driver.DriverNumber == current.DriverNumber,
            lapsByDriver.GetValueOrDefault(driver.DriverNumber) ?? [],
            stintsByDriver.GetValueOrDefault(driver.DriverNumber) ?? [],
            pitsByDriver.GetValueOrDefault(driver.DriverNumber) ?? [],
            hideSlowLaps)).ToList();

        var tyre = displayed.SelectMany(driver => BuildTyres(
            driver,
            stintsByDriver.GetValueOrDefault(driver.DriverNumber) ?? [],
            lapsByDriver.GetValueOrDefault(driver.DriverNumber) ?? [])).ToList();

        var pitBars = displayed.SelectMany(driver => (pitsByDriver.GetValueOrDefault(driver.DriverNumber) ?? [])
            .Where(stop => stop.LapNumber is not null)
            .Select(stop => new PitStopBar(driver, stop.LapNumber!.Value, SessionGraphResolver.PitLaneSeconds(stop), stop.StopDuration))).ToList();

        if (chart == SessionChartKind.TyreStrategy && tyre.Count == 0)
        {
            return new SessionChartResult(SessionGraphStatus.Empty, null, "No tyre stints are available for this driver in this session.", sessionDrivers, current);
        }

        if (chart == SessionChartKind.PitStops && pitBars.Count == 0 && !pitFailed)
        {
            var empty = new SessionChartData(
                chart,
                choice,
                current,
                comparison,
                sessionDrivers,
                lapSeries,
                tyre,
                pitBars,
                false,
                stintFailed,
                "No pit stops recorded for this driver in this session.");
            return new SessionChartResult(SessionGraphStatus.Empty, empty, empty.Summary, sessionDrivers, current);
        }

        var data = new SessionChartData(
            chart,
            choice,
            current,
            comparison,
            sessionDrivers,
            lapSeries,
            tyre,
            pitBars,
            pitFailed,
            stintFailed,
            BuildSummary(chart, current, comparison, lapSeries, tyre, pitBars, hideSlowLaps));
        return new SessionChartResult(SessionGraphStatus.Ok, data, data.Summary, sessionDrivers, current);
    }

    private TimeSpan TtlFor(OpenF1Session session)
    {
        var ended = session.DateEnd ?? session.DateStart;
        if (ended is not null && _clock.UtcNow - ended.Value < TimeSpan.FromHours(24) && _clock.UtcNow >= ended.Value)
        {
            return SessionGraphCache.RecentTtl;
        }

        return SessionGraphCache.HistoricalTtl;
    }

    private async Task<SessionGraphFetch<T>> CachedAsync<T>(
        string key,
        TimeSpan ttl,
        int bytes,
        Func<CancellationToken, Task<SessionGraphFetch<T>>> factory,
        CancellationToken cancellationToken)
    {
        if (_cache.TryGet(key, out SessionGraphFetch<T>? cached) && cached is not null)
        {
            return cached;
        }

        var lazy = _inflight.GetOrAdd(key, _ => new Lazy<Task<object?>>(async () =>
        {
            var result = await factory(CancellationToken.None).ConfigureAwait(false);
            if (result.Status is SessionGraphFetchStatus.Ok)
            {
                _cache.Set(key, result, ttl, bytes);
            }
            else if (result.Status is SessionGraphFetchStatus.Empty)
            {
                _cache.Set(key, result, SessionGraphCache.EmptyTtl, 64);
            }

            return result;
        }));

        try
        {
            var shared = await lazy.Value.WaitAsync(cancellationToken).ConfigureAwait(false);
            return shared is SessionGraphFetch<T> typed
                ? typed
                : new SessionGraphFetch<T>(SessionGraphFetchStatus.Error, default);
        }
        finally
        {
            if (lazy.IsValueCreated && lazy.Value.IsCompleted)
            {
                _inflight.TryRemove(key, out _);
            }
        }
    }

    private static DriverLapSeries BuildLapSeries(
        SessionDriverOption driver,
        bool isCurrent,
        IReadOnlyList<OpenF1Lap> laps,
        IReadOnlyList<OpenF1Stint> stints,
        IReadOnlyList<OpenF1PitStop> pits,
        bool hideSlowLaps)
    {
        var pitIn = pits.Where(stop => stop.LapNumber is not null).Select(stop => stop.LapNumber!.Value).ToHashSet();
        var ordered = laps.OrderBy(lap => lap.LapNumber).ToList();
        var timed = ordered.Where(lap => lap.LapDuration is > 0).Select(lap => lap.LapDuration!.Value).ToList();
        var best = timed.Count == 0 ? (double?)null : timed.Min();
        var fastest = best is null ? (int?)null : ordered.First(lap => lap.LapDuration == best).LapNumber;
        var points = ordered.Select(lap =>
        {
            var compound = stints.FirstOrDefault(stint =>
                stint.LapStart is not null
                && lap.LapNumber >= stint.LapStart
                && (stint.LapEnd is null || lap.LapNumber <= stint.LapEnd))?.Compound;
            var hidden = hideSlowLaps && best is not null && lap.LapDuration is double duration && SessionGraphResolver.IsSlowLap(duration, best.Value);
            return new LapChartPoint(
                lap.LapNumber,
                lap.LapDuration,
                lap.IsPitOutLap,
                pitIn.Contains(lap.LapNumber),
                SessionGraphResolver.CompoundName(compound),
                lap.DurationSector1,
                lap.DurationSector2,
                lap.DurationSector3,
                hidden);
        }).ToList();

        return new DriverLapSeries(
            driver,
            isCurrent,
            points,
            timed.Count,
            best,
            pitIn.Count,
            fastest,
            points.Count(point => point.HiddenSlow));
    }

    private static IEnumerable<TyreStintBar> BuildTyres(
        SessionDriverOption driver,
        IReadOnlyList<OpenF1Stint> stints,
        IReadOnlyList<OpenF1Lap> laps)
    {
        var lastLap = laps.Count == 0 ? (int?)null : laps.Max(lap => lap.LapNumber);
        foreach (var stint in stints.OrderBy(item => item.StintNumber))
        {
            var interval = SessionGraphResolver.StintPlotInterval(stint.LapStart, stint.LapEnd, lastLap);
            var end = stint.LapEnd ?? lastLap;
            int? count = stint.LapStart is not null && end is not null ? end - stint.LapStart + 1 : null;
            yield return new TyreStintBar(
                driver,
                stint.StintNumber,
                SessionGraphResolver.CompoundName(stint.Compound),
                stint.LapStart,
                end,
                count,
                stint.TyreAgeAtStart,
                interval?.Start,
                interval?.End,
                interval is null);
        }
    }

    private static string BuildSummary(
        SessionChartKind chart,
        SessionDriverOption current,
        SessionDriverOption? comparison,
        IReadOnlyList<DriverLapSeries> laps,
        IReadOnlyList<TyreStintBar> tyres,
        IReadOnlyList<PitStopBar> pits,
        bool hideSlow)
    {
        var versus = comparison is null ? current.Acronym : $"{current.Acronym} and {comparison.Acronym}";
        return chart switch
        {
            SessionChartKind.LapTimes => $"{versus}: {laps.FirstOrDefault()?.LapsCompleted ?? 0} laps with a recorded time" + (hideSlow ? ", with slow laps hidden on the chart." : "."),
            SessionChartKind.TyreStrategy => $"{versus}: {tyres.Count} {(tyres.Count == 1 ? "tyre stint" : "tyre stints")}.",
            _ => pits.Count == 0 ? "No pit stops recorded for this driver in this session." : $"{versus}: {pits.Count} {(pits.Count == 1 ? "pit-lane visit" : "pit-lane visits")}."
        };
    }

    private static SessionDriverOption ToOption(OpenF1Driver driver) =>
        new(
            driver.DriverNumber,
            string.IsNullOrWhiteSpace(driver.NameAcronym) ? driver.DriverNumber.ToString() : driver.NameAcronym.Trim().ToUpperInvariant(),
            string.IsNullOrWhiteSpace(driver.FullName) ? $"{driver.FirstName} {driver.LastName}".Trim() : driver.FullName.Trim(),
            driver.TeamName ?? "Unknown team",
            SessionGraphResolver.NormaliseColour(driver.TeamColour));

    private static bool IsHardFailure(SessionGraphFetchStatus status) =>
        status is SessionGraphFetchStatus.Error or SessionGraphFetchStatus.Timeout or SessionGraphFetchStatus.RateLimited or SessionGraphFetchStatus.Unauthorised;

    private static SessionGraphOutcome<SessionWeekendContext> FailWeekend(SessionGraphFetchStatus status) =>
        status == SessionGraphFetchStatus.RateLimited
            ? new SessionGraphOutcome<SessionWeekendContext>(SessionGraphStatus.RateLimited, null, "OpenF1 is receiving too many requests. Try again in a moment.")
            : new SessionGraphOutcome<SessionWeekendContext>(SessionGraphStatus.Failed, null, "Session data could not be loaded.");

    private static SessionChartResult FailChart(
        SessionGraphFetchStatus status,
        IReadOnlyList<SessionDriverOption>? drivers = null,
        SessionDriverOption? current = null) =>
        status == SessionGraphFetchStatus.RateLimited
            ? new SessionChartResult(SessionGraphStatus.RateLimited, null, "OpenF1 is receiving too many requests. Try again in a moment.", drivers, current)
            : new SessionChartResult(SessionGraphStatus.Failed, null, "Session data could not be loaded.", drivers, current);
}
