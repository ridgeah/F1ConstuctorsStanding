namespace F1Constructors.Core;

public sealed record QualifyingResultRow(
    int? GridPosition,
    string DriverId,
    string DriverName,
    int? CarNumber,
    string TeamId,
    string TeamName,
    string? Q1,
    string? Q2,
    string? Q3);
