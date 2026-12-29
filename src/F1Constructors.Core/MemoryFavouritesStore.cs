namespace F1Constructors.Core;

public sealed class MemoryFavouritesBacking
{
    public List<string> DriverIds { get; } = [];
    public List<string> TeamIds { get; } = [];
}

public sealed class MemoryFavouritesStore : IFavouritesStore
{
    private readonly MemoryFavouritesBacking _backing;

    public MemoryFavouritesStore(MemoryFavouritesBacking? backing = null)
    {
        _backing = backing ?? new MemoryFavouritesBacking();
    }

    public Task<FavouritesSnapshot> GetAsync(CancellationToken cancellationToken = default) =>
        Task.FromResult(Snapshot());

    public Task<FavouritesSnapshot> ToggleDriverAsync(string driverId, CancellationToken cancellationToken = default)
    {
        Toggle(_backing.DriverIds, driverId);
        return Task.FromResult(Snapshot());
    }

    public Task<FavouritesSnapshot> ToggleTeamAsync(string teamId, CancellationToken cancellationToken = default)
    {
        Toggle(_backing.TeamIds, teamId);
        return Task.FromResult(Snapshot());
    }

    private FavouritesSnapshot Snapshot() =>
        new(_backing.DriverIds.ToList(), _backing.TeamIds.ToList());

    private static void Toggle(List<string> ids, string id)
    {
        if (string.IsNullOrWhiteSpace(id))
        {
            return;
        }

        if (!ids.Remove(id))
        {
            ids.Add(id);
        }
    }
}
