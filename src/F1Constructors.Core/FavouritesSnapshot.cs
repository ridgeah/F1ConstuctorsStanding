namespace F1Constructors.Core;

public sealed record FavouritesSnapshot(
    IReadOnlyList<string> DriverIds,
    IReadOnlyList<string> TeamIds)
{
    public static FavouritesSnapshot Empty { get; } = new([], []);

    public bool IsDriverFavourite(string driverId) =>
        DriverIds.Contains(driverId, StringComparer.Ordinal);

    public bool IsTeamFavourite(string teamId) =>
        TeamIds.Contains(teamId, StringComparer.Ordinal);
}
