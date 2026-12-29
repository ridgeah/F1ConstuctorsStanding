namespace F1Constructors.Core;

public interface ISeasonsClient
{
    Task<IReadOnlyList<SeasonInfo>> GetAsync(CancellationToken cancellationToken = default);
}
