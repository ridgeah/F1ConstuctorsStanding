namespace F1Constructors.Core;

public sealed record RaceResultRow(
    int? Position,
    string DriverId,
    string DriverName,
    int? CarNumber,
    string TeamId,
    string TeamName,
    int? GridPosition,
    decimal Points,
    string? Time,
    string? FastestLap);
