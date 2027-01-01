namespace F1Constructors.Core;

public interface ISessionGraphService
{
    event Action? WaitingChanged;

    bool IsWaitingForRateLimit { get; }

    Task<SessionGraphOutcome<SessionWeekendContext>> ResolveWeekendAsync(
        int season,
        DriverPage driver,
        int round,
        RaceWeekend weekend,
        CancellationToken cancellationToken = default);

    Task<SessionChartResult> LoadChartAsync(
        SessionWeekendContext weekend,
        string sessionDisplayName,
        SessionChartKind chart,
        int? comparisonDriverNumber,
        bool hideSlowLaps,
        CancellationToken cancellationToken = default);
}

public sealed record SessionChartResult(
    SessionGraphStatus Status,
    SessionChartData? Data,
    string? Message = null,
    IReadOnlyList<SessionDriverOption>? SessionDrivers = null,
    SessionDriverOption? CurrentDriver = null);
