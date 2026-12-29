namespace F1Constructors.Core;

public interface IDriversChampionshipClient
{
    Task<DriversChampionship> GetAsync(int season, CancellationToken cancellationToken = default);
}
