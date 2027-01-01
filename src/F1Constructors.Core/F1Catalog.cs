namespace F1Constructors.Core;

public sealed class F1Catalog : IF1Catalog
{
    private static readonly TimeSpan CurrentTtl = TimeSpan.FromMinutes(10);
    private static readonly TimeSpan HistoricalTtl = TimeSpan.FromHours(12);

    private readonly ISeasonCalendarClient _calendars;
    private readonly IWeekendResultsClient _weekends;
    private readonly IDriversChampionshipClient _drivers;
    private readonly IConstructorsChampionshipClient _constructors;
    private readonly IEntityClient _entities;
    private readonly ISeasonsClient _seasons;
    private readonly IResponseCache _cache;
    private readonly IClock _clock;

    public F1Catalog(
        ISeasonCalendarClient calendars,
        IWeekendResultsClient weekends,
        IDriversChampionshipClient drivers,
        IConstructorsChampionshipClient constructors,
        IEntityClient entities,
        ISeasonsClient seasons,
        IResponseCache cache,
        IClock clock)
    {
        _calendars = calendars;
        _weekends = weekends;
        _drivers = drivers;
        _constructors = constructors;
        _entities = entities;
        _seasons = seasons;
        _cache = cache;
        _clock = clock;
    }

    public Task<CachedResult<IReadOnlyList<SeasonInfo>>> GetSeasonsAsync(
        CancellationToken cancellationToken = default) =>
        _cache.GetOrCreateAsync("seasons", HistoricalTtl, _seasons.GetAsync, cancellationToken);

    public async Task<int> GetDefaultSeasonAsync(CancellationToken cancellationToken = default)
    {
        var current = await CachedCalendarCurrentAsync(cancellationToken);
        var next = await CachedCalendarAsync(current.Value.Season + 1, cancellationToken);
        return SeasonResolver.Resolve(_clock.UtcNow, current.Value, next.Value);
    }

    public async Task<CachedResult<HomeSnapshot>> GetHomeAsync(
        int? season,
        CancellationToken cancellationToken = default)
    {
        var defaultSeason = await GetDefaultSeasonAsync(cancellationToken);
        var selected = season ?? defaultSeason;
        var current = await CachedCalendarCurrentAsync(cancellationToken);
        var selectedCalendar = selected == current.Value.Season
            ? current
            : await CachedCalendarAsync(selected, cancellationToken);
        var nextSeasonCalendar = await CachedCalendarAsync(current.Value.Season + 1, cancellationToken);

        var now = _clock.UtcNow;
        var nextRace = selectedCalendar.Value.NextRace(now);
        var nextRaceSeason = nextRace is null ? (int?)null : selected;
        if (nextRace is null)
        {
            nextRace = current.Value.NextRace(now);
            nextRaceSeason = nextRace is null ? null : current.Value.Season;
        }

        if (nextRace is null)
        {
            nextRace = nextSeasonCalendar.Value.NextRace(now);
            nextRaceSeason = nextRace is null ? null : nextSeasonCalendar.Value.Season;
        }

        var latest = selectedCalendar.Value.LatestCompleted(now);
        var latestSeason = latest is null ? (int?)null : selected;
        if (latest is null)
        {
            latest = current.Value.LatestCompleted(now);
            latestSeason = latest is null ? null : current.Value.Season;
        }

        var drivers = await GetDriversChampionshipAsync(selected, cancellationToken);
        var constructors = await GetConstructorsChampionshipAsync(selected, cancellationToken);
        var championshipSeason = selected;
        var fromPrevious = false;
        if (drivers.Value.IsEmpty && constructors.Value.IsEmpty && selected != current.Value.Season)
        {
            drivers = await GetDriversChampionshipAsync(current.Value.Season, cancellationToken);
            constructors = await GetConstructorsChampionshipAsync(current.Value.Season, cancellationToken);
            championshipSeason = current.Value.Season;
            fromPrevious = true;
        }

        var snapshot = new HomeSnapshot(
            defaultSeason,
            selected,
            championshipSeason,
            fromPrevious,
            nextRace,
            nextRaceSeason,
            latest,
            latestSeason,
            drivers.Value.Standings.Take(3).ToList(),
            constructors.Value.Standings.Take(3).ToList(),
            nextRace is null);

        var stale = current.IsStale
            || selectedCalendar.IsStale
            || nextSeasonCalendar.IsStale
            || drivers.IsStale
            || constructors.IsStale;
        return new CachedResult<HomeSnapshot>(snapshot, stale, current.FetchedAt);
    }

    public Task<CachedResult<SeasonCalendar>> GetCalendarAsync(
        int season,
        CancellationToken cancellationToken = default) =>
        CachedCalendarAsync(season, cancellationToken);

    public async Task<CachedResult<WeekendResults>> GetWeekendAsync(
        int season,
        int round,
        CancellationToken cancellationToken = default)
    {
        var calendar = await CachedCalendarAsync(season, cancellationToken);
        var includeSprint = calendar.Value.Rounds.FirstOrDefault(item => item.Round == round)?.HasSprint ?? true;
        return await _cache.GetOrCreateAsync(
            $"weekend:{season}:{round}",
            TtlFor(season),
            ct => _weekends.GetAsync(season, round, includeSprint, ct),
            cancellationToken);
    }

    public async Task<CachedResult<DriversChampionship>> GetDriversChampionshipAsync(
        int season,
        CancellationToken cancellationToken = default)
    {
        try
        {
            return await _cache.GetOrCreateAsync(
                $"drivers:v2:{season}",
                TtlFor(season),
                ct => _drivers.GetAsync(season, ct),
                cancellationToken);
        }
        catch (DriversChampionshipException ex)
        {
            throw new F1ApiException(ex.Message, ex);
        }
    }

    public async Task<CachedResult<ConstructorsChampionship>> GetConstructorsChampionshipAsync(
        int season,
        CancellationToken cancellationToken = default)
    {
        try
        {
            return await _cache.GetOrCreateAsync(
                $"constructors:{season}",
                TtlFor(season),
                ct => _constructors.GetAsync(season, ct),
                cancellationToken);
        }
        catch (ConstructorsChampionshipException ex)
        {
            throw new F1ApiException(ex.Message, ex);
        }
    }

    public Task<CachedResult<DriverPage>> GetDriverAsync(
        int season,
        string driverId,
        CancellationToken cancellationToken = default) =>
        _cache.GetOrCreateAsync(
            $"driver:v2:{season}:{driverId}",
            TtlFor(season),
            ct => _entities.GetDriverAsync(season, driverId, ct),
            cancellationToken);

    public Task<CachedResult<TeamPage>> GetTeamAsync(
        int season,
        string teamId,
        CancellationToken cancellationToken = default) =>
        _cache.GetOrCreateAsync(
            $"team:v2:{season}:{teamId}",
            TtlFor(season),
            ct => _entities.GetTeamAsync(season, teamId, ct),
            cancellationToken);

    public Task<CachedResult<CircuitPage>> GetCircuitAsync(
        int season,
        string circuitId,
        CancellationToken cancellationToken = default) =>
        _cache.GetOrCreateAsync(
            $"circuit:{circuitId}",
            HistoricalTtl,
            ct => _entities.GetCircuitAsync(circuitId, ct),
            cancellationToken);

    private Task<CachedResult<SeasonCalendar>> CachedCalendarCurrentAsync(CancellationToken cancellationToken) =>
        _cache.GetOrCreateAsync("calendar:current", CurrentTtl, _calendars.GetCurrentAsync, cancellationToken);

    private Task<CachedResult<SeasonCalendar>> CachedCalendarAsync(int season, CancellationToken cancellationToken) =>
        _cache.GetOrCreateAsync(
            $"calendar:{season}",
            TtlFor(season),
            ct => _calendars.GetAsync(season, ct),
            cancellationToken);

    private TimeSpan TtlFor(int season) =>
        season >= _clock.UtcNow.Year ? CurrentTtl : HistoricalTtl;
}
