namespace F1Constructors.Core;

public interface IFavouritesStore
{
    Task<FavouritesSnapshot> GetAsync(CancellationToken cancellationToken = default);

    Task<FavouritesSnapshot> ToggleDriverAsync(string driverId, CancellationToken cancellationToken = default);

    Task<FavouritesSnapshot> ToggleTeamAsync(string teamId, CancellationToken cancellationToken = default);
}
