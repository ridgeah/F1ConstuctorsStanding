namespace F1Constructors.Core;

public interface IEntityClient
{
    Task<DriverPage> GetDriverAsync(int season, string driverId, CancellationToken cancellationToken = default);

    Task<TeamPage> GetTeamAsync(int season, string teamId, CancellationToken cancellationToken = default);

    Task<CircuitPage> GetCircuitAsync(string circuitId, CancellationToken cancellationToken = default);
}
