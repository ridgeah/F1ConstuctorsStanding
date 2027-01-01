namespace F1Constructors.Core;

public sealed record DriverStanding(
    int Position,
    string DriverId,
    string DriverName,
    int? CarNumber,
    string TeamId,
    string TeamName,
    string? Nationality,
    decimal Points,
    int Wins,
    decimal GapToLeader,
    string? ImageUrl = null,
    string? ShortName = null);
