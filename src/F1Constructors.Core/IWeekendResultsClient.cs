namespace F1Constructors.Core;

public interface IWeekendResultsClient
{
    Task<WeekendResults> GetAsync(int season, int round, CancellationToken cancellationToken = default);

    Task<WeekendResults> GetAsync(int season, int round, bool includeSprint, CancellationToken cancellationToken = default);
}
