namespace F1Constructors.Core;

public sealed record WeekendResults(
    int Season,
    int Round,
    string RaceName,
    string CircuitId,
    string CircuitName,
    IReadOnlyList<RaceResultRow> Race,
    IReadOnlyList<QualifyingResultRow> Qualifying,
    IReadOnlyList<RaceResultRow> SprintRace,
    IReadOnlyList<QualifyingResultRow> SprintQualifying)
{
    public bool HasSprint => SprintRace.Count > 0 || SprintQualifying.Count > 0;

    public bool IsEmpty =>
        Race.Count == 0 && Qualifying.Count == 0 && SprintRace.Count == 0 && SprintQualifying.Count == 0;

    public static WeekendResults Empty(int season, int round) =>
        new(season, round, string.Empty, string.Empty, string.Empty, [], [], [], []);
}
