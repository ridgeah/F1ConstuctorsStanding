namespace F1Constructors.Core;

public sealed record DriverSeasonResult(
    int Round,
    string RaceName,
    string CircuitId,
    string CircuitName,
    int? FinishPosition,
    int? GridPosition,
    decimal Points,
    string? Time,
    int? SprintFinishPosition,
    decimal? SprintPoints);
