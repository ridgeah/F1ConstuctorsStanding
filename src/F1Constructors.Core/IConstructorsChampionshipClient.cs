namespace F1Constructors.Core;

public interface IConstructorsChampionshipClient
{
    Task<ConstructorsChampionship> GetAsync(int season, CancellationToken cancellationToken = default);
}
