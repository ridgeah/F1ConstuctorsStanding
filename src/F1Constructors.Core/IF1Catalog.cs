namespace F1Constructors.Core;

public interface IF1Catalog
{
    Task<CachedResult<IReadOnlyList<SeasonInfo>>> GetSeasonsAsync(CancellationToken cancellationToken = default);

    Task<int> GetDefaultSeasonAsync(CancellationToken cancellationToken = default);

    Task<CachedResult<HomeSnapshot>> GetHomeAsync(int? season, CancellationToken cancellationToken = default);

    Task<CachedResult<SeasonCalendar>> GetCalendarAsync(int season, CancellationToken cancellationToken = default);

    Task<CachedResult<WeekendResults>> GetWeekendAsync(int season, int round, CancellationToken cancellationToken = default);

    Task<CachedResult<DriversChampionship>> GetDriversChampionshipAsync(int season, CancellationToken cancellationToken = default);

    Task<CachedResult<ConstructorsChampionship>> GetConstructorsChampionshipAsync(int season, CancellationToken cancellationToken = default);

    Task<CachedResult<DriverPage>> GetDriverAsync(int season, string driverId, CancellationToken cancellationToken = default);

    Task<CachedResult<TeamPage>> GetTeamAsync(int season, string teamId, CancellationToken cancellationToken = default);

    Task<CachedResult<CircuitPage>> GetCircuitAsync(int season, string circuitId, CancellationToken cancellationToken = default);
}
