namespace F1Constructors.Core;

public sealed record TeamPage(
    string TeamId,
    string TeamName,
    string? Nationality,
    int? FirstAppearance,
    int? ConstructorsChampionships,
    int? DriversChampionships,
    int? ChampionshipPosition,
    decimal? Points,
    int? Wins,
    IReadOnlyList<TeamDriverRow> Drivers)
{
    public bool IsMissing => string.IsNullOrWhiteSpace(TeamName);

    public static TeamPage Missing(string teamId) =>
        new(teamId, string.Empty, null, null, null, null, null, null, null, []);
}
