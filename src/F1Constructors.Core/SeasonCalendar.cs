namespace F1Constructors.Core;

public sealed record SeasonCalendar(
    int Season,
    IReadOnlyList<RaceWeekend> Rounds)
{
    public bool IsEmpty => Rounds.Count == 0;

    public static SeasonCalendar Empty(int season) => new(season, []);

    public RaceWeekend? NextRace(DateTimeOffset now) =>
        Rounds
            .Where(round => round.IsUpcoming(now))
            .OrderBy(round => round.RaceStartUtc ?? (round.RaceDate is null ? DateTimeOffset.MaxValue : new DateTimeOffset(round.RaceDate.Value.ToDateTime(TimeOnly.MinValue), TimeSpan.Zero)))
            .FirstOrDefault();

    public RaceWeekend? LatestCompleted(DateTimeOffset now) =>
        Rounds
            .Where(round => round.IsComplete(now))
            .OrderByDescending(round => round.Round)
            .FirstOrDefault();
}
