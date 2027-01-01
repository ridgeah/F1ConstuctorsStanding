namespace F1Constructors.Core;

public enum SessionGraphStatus
{
    Ok,
    Empty,
    UnsupportedSeason,
    NoCalendarMatch,
    NoSession,
    DriverMissing,
    Upcoming,
    Live,
    RateLimited,
    Failed,
    ChartLibraryFailed
}

public enum SessionGraphFetchStatus
{
    Ok,
    Empty,
    RateLimited,
    Unauthorised,
    Error,
    Timeout
}

public enum SessionChartKind
{
    LapTimes,
    TyreStrategy,
    PitStops
}

public enum OpenF1RequestPriority
{
    Headshot,
    Graph
}

public sealed record SessionGraphFetch<T>(
    SessionGraphFetchStatus Status,
    T? Value,
    TimeSpan? RetryAfter = null);

public sealed record SessionGraphOutcome<T>(
    SessionGraphStatus Status,
    T? Value,
    string? Message = null);

public sealed record OpenF1Meeting(
    int MeetingKey,
    string? MeetingName,
    int? Year,
    string? CountryName,
    string? Location,
    string? CircuitShortName,
    DateTimeOffset? DateStart,
    DateTimeOffset? DateEnd,
    bool IsCancelled);

public sealed record OpenF1Session(
    int SessionKey,
    int MeetingKey,
    string? SessionName,
    string? SessionType,
    int? Year,
    DateTimeOffset? DateStart,
    DateTimeOffset? DateEnd,
    string? CountryName,
    string? Location,
    string? CircuitShortName,
    bool IsCancelled);

public sealed record OpenF1Driver(
    int? SessionKey,
    int DriverNumber,
    string? NameAcronym,
    string? FullName,
    string? FirstName,
    string? LastName,
    string? TeamName,
    string? TeamColour);

public sealed record OpenF1Lap(
    int DriverNumber,
    int LapNumber,
    DateTimeOffset? DateStart,
    double? LapDuration,
    bool IsPitOutLap,
    double? DurationSector1,
    double? DurationSector2,
    double? DurationSector3);

public sealed record OpenF1Stint(
    int DriverNumber,
    int StintNumber,
    int? LapStart,
    int? LapEnd,
    string? Compound,
    int? TyreAgeAtStart);

public sealed record OpenF1PitStop(
    int DriverNumber,
    int? LapNumber,
    DateTimeOffset? Date,
    double? LaneDuration,
    double? PitDuration,
    double? StopDuration);

public sealed record SessionChoice(
    string DisplayName,
    OpenF1Session Session,
    bool Upcoming,
    bool Live,
    bool Cancelled);

public sealed record SessionWeekendContext(
    int Season,
    DriverPage Driver,
    int Round,
    RaceWeekend Weekend,
    OpenF1Session Race,
    IReadOnlyList<SessionChoice> Sessions);

public sealed record SessionDriverOption(
    int DriverNumber,
    string Acronym,
    string Name,
    string TeamName,
    string? TeamColour);

public sealed record LapChartPoint(
    int LapNumber,
    double? LapDuration,
    bool PitOut,
    bool PitIn,
    string? Compound,
    double? Sector1,
    double? Sector2,
    double? Sector3,
    bool HiddenSlow);

public sealed record DriverLapSeries(
    SessionDriverOption Driver,
    bool IsCurrent,
    IReadOnlyList<LapChartPoint> Laps,
    int LapsCompleted,
    double? BestLap,
    int PitVisits,
    int? FastestLapNumber,
    int HiddenSlowLaps);

public sealed record TyreStintBar(
    SessionDriverOption Driver,
    int StintNumber,
    string Compound,
    int? LapStart,
    int? LapEnd,
    int? LapCount,
    int? TyreAgeAtStart,
    double? PlotStart,
    double? PlotEnd,
    bool Incomplete);

public sealed record PitStopBar(
    SessionDriverOption Driver,
    int LapNumber,
    double? LaneSeconds,
    double? StopSeconds);

public sealed record SessionChartData(
    SessionChartKind Kind,
    SessionChoice Session,
    SessionDriverOption CurrentDriver,
    SessionDriverOption? ComparisonDriver,
    IReadOnlyList<SessionDriverOption> SessionDrivers,
    IReadOnlyList<DriverLapSeries> LapSeries,
    IReadOnlyList<TyreStintBar> TyreStints,
    IReadOnlyList<PitStopBar> PitStops,
    bool PitMarkersUnavailable,
    bool StintsUnavailable,
    string Summary);
