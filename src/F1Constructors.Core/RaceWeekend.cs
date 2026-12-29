namespace F1Constructors.Core;

public sealed record RaceWeekend(
    int Round,
    string RaceId,
    string RaceName,
    string CircuitId,
    string CircuitName,
    string Country,
    string City,
    DateTimeOffset? RaceStartUtc,
    DateOnly? RaceDate,
    bool HasSprint,
    string? WinnerDriverId,
    string? WinnerName,
    string? WinnerTeamId,
    IReadOnlyList<SessionTime> Sessions)
{
    public bool IsComplete(DateTimeOffset now) =>
        WinnerDriverId is not null
        || (RaceStartUtc is not null && RaceStartUtc < now)
        || (RaceStartUtc is null && RaceDate is not null && RaceDate < DateOnly.FromDateTime(now.UtcDateTime));

    public bool IsUpcoming(DateTimeOffset now) =>
        !IsComplete(now) && (
            (RaceStartUtc is not null && RaceStartUtc > now)
            || (RaceStartUtc is null && RaceDate is not null && RaceDate >= DateOnly.FromDateTime(now.UtcDateTime)));
}
