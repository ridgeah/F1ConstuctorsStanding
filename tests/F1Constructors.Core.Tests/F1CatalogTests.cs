using F1Constructors.Core;

namespace F1Constructors.Core.Tests;

public class F1CatalogTests
{
    [Fact]
    public async Task GetHomeAsync_on_29_dec_2026_shows_off_season_latest_result_and_leaders()
    {
        var catalog = CreateCatalog(
            now: new DateTimeOffset(2026, 12, 29, 11, 0, 0, TimeSpan.Zero),
            current: Completed2026(),
            nextYear: SeasonCalendar.Empty(2027),
            drivers: Championship2026(),
            constructors: Constructors2026());

        var home = await catalog.GetHomeAsync(season: null);

        Assert.Equal(2026, home.Value.DefaultSeason);
        Assert.True(home.Value.IsOffSeason);
        Assert.Null(home.Value.NextRace);
        Assert.Equal(23, home.Value.LatestResult?.Round);
        Assert.Equal("Max Verstappen", home.Value.LatestResult?.WinnerName);
        Assert.Equal("antonelli", home.Value.TopDrivers[0].DriverId);
        Assert.Equal("mercedes", home.Value.TopConstructors[0].TeamId);
        Assert.False(home.Value.ChampionshipsFromPreviousSeason);
    }

    [Fact]
    public async Task GetHomeAsync_rolls_to_next_season_and_keeps_previous_championships_until_results_exist()
    {
        var catalog = CreateCatalog(
            now: new DateTimeOffset(2026, 12, 29, 11, 0, 0, TimeSpan.Zero),
            current: Completed2026(),
            nextYear: Upcoming2027(),
            drivers: Championship2026(),
            constructors: Constructors2026(),
            emptySeason: 2027);

        var home = await catalog.GetHomeAsync(season: null);

        Assert.Equal(2027, home.Value.DefaultSeason);
        Assert.Equal(1, home.Value.NextRace?.Round);
        Assert.Equal(2026, home.Value.ChampionshipSeason);
        Assert.True(home.Value.ChampionshipsFromPreviousSeason);
        Assert.Equal("antonelli", home.Value.TopDrivers[0].DriverId);
    }

    [Fact]
    public async Task GetDefaultSeasonAsync_stays_on_2026_when_2027_is_unpublished()
    {
        var catalog = CreateCatalog(
            now: new DateTimeOffset(2026, 12, 29, 11, 0, 0, TimeSpan.Zero),
            current: Completed2026(),
            nextYear: SeasonCalendar.Empty(2027),
            drivers: Championship2026(),
            constructors: Constructors2026());

        var season = await catalog.GetDefaultSeasonAsync();

        Assert.Equal(2026, season);
    }

    private static F1Catalog CreateCatalog(
        DateTimeOffset now,
        SeasonCalendar current,
        SeasonCalendar nextYear,
        DriversChampionship drivers,
        ConstructorsChampionship constructors,
        int? emptySeason = null)
    {
        var clock = new FixedClock(now);
        return new F1Catalog(
            new FakeCalendarClient(current, nextYear),
            new FakeWeekendClient(),
            new FakeDriversClient(drivers, emptySeason),
            new FakeConstructorsClient(constructors, emptySeason),
            new FakeEntityClient(),
            new FakeSeasonsClient(),
            new MemoryResponseCache(clock),
            clock);
    }

    private static SeasonCalendar Completed2026() =>
        new(2026, [
            Weekend(23, "2026-12-06T13:00:00Z", "max_verstappen", "Max Verstappen", "red_bull")
        ]);

    private static SeasonCalendar Upcoming2027() =>
        new(2027, [
            Weekend(1, "2027-03-07T04:00:00Z", null, null, null)
        ]);

    private static RaceWeekend Weekend(
        int round,
        string start,
        string? winnerId,
        string? winnerName,
        string? teamId) =>
        new(
            round,
            $"race_{round}",
            $"Round {round}",
            "yas_marina",
            "Yas Marina Circuit",
            "United Arab Emirates",
            "Abu Dhabi",
            DateTimeOffset.Parse(start),
            DateOnly.FromDateTime(DateTimeOffset.Parse(start).UtcDateTime),
            false,
            winnerId,
            winnerName,
            teamId,
            []);

    private static DriversChampionship Championship2026() =>
        new(2026, [
            new DriverStanding(1, "antonelli", "Andrea Kimi Antonelli", 12, "mercedes", "Mercedes Formula 1 Team", "Italy", 442, 10, 0)
        ]);

    private static ConstructorsChampionship Constructors2026() =>
        new(2026, [
            new ConstructorStanding(1, "mercedes", "Mercedes Formula 1 Team", "Germany", 736, 13)
        ]);

    private sealed class FixedClock : IClock
    {
        public FixedClock(DateTimeOffset utcNow) => UtcNow = utcNow;
        public DateTimeOffset UtcNow { get; }
    }

    private sealed class FakeCalendarClient : ISeasonCalendarClient
    {
        private readonly SeasonCalendar _current;
        private readonly SeasonCalendar _nextYear;

        public FakeCalendarClient(SeasonCalendar current, SeasonCalendar nextYear)
        {
            _current = current;
            _nextYear = nextYear;
        }

        public Task<SeasonCalendar> GetCurrentAsync(CancellationToken cancellationToken = default) =>
            Task.FromResult(_current);

        public Task<SeasonCalendar> GetAsync(int season, CancellationToken cancellationToken = default) =>
            Task.FromResult(season == _current.Season ? _current : season == _nextYear.Season ? _nextYear : SeasonCalendar.Empty(season));
    }

    private sealed class FakeWeekendClient : IWeekendResultsClient
    {
        public Task<WeekendResults> GetAsync(int season, int round, CancellationToken cancellationToken = default) =>
            Task.FromResult(WeekendResults.Empty(season, round));

        public Task<WeekendResults> GetAsync(int season, int round, bool includeSprint, CancellationToken cancellationToken = default) =>
            Task.FromResult(WeekendResults.Empty(season, round));
    }

    private sealed class FakeDriversClient : IDriversChampionshipClient
    {
        private readonly DriversChampionship _championship;
        private readonly int? _emptySeason;

        public FakeDriversClient(DriversChampionship championship, int? emptySeason)
        {
            _championship = championship;
            _emptySeason = emptySeason;
        }

        public Task<DriversChampionship> GetAsync(int season, CancellationToken cancellationToken = default) =>
            Task.FromResult(season == _emptySeason ? new DriversChampionship(season, []) : _championship);
    }

    private sealed class FakeConstructorsClient : IConstructorsChampionshipClient
    {
        private readonly ConstructorsChampionship _championship;
        private readonly int? _emptySeason;

        public FakeConstructorsClient(ConstructorsChampionship championship, int? emptySeason)
        {
            _championship = championship;
            _emptySeason = emptySeason;
        }

        public Task<ConstructorsChampionship> GetAsync(int season, CancellationToken cancellationToken = default) =>
            Task.FromResult(season == _emptySeason ? new ConstructorsChampionship(season, []) : _championship);
    }

    private sealed class FakeEntityClient : IEntityClient
    {
        public Task<DriverPage> GetDriverAsync(int season, string driverId, CancellationToken cancellationToken = default) =>
            Task.FromResult(DriverPage.Missing(driverId));

        public Task<TeamPage> GetTeamAsync(int season, string teamId, CancellationToken cancellationToken = default) =>
            Task.FromResult(TeamPage.Missing(teamId));

        public Task<CircuitPage> GetCircuitAsync(string circuitId, CancellationToken cancellationToken = default) =>
            Task.FromResult(CircuitPage.Missing(circuitId));
    }

    private sealed class FakeSeasonsClient : ISeasonsClient
    {
        public Task<IReadOnlyList<SeasonInfo>> GetAsync(CancellationToken cancellationToken = default) =>
            Task.FromResult<IReadOnlyList<SeasonInfo>>([new SeasonInfo(2026, "2026")]);
    }
}
