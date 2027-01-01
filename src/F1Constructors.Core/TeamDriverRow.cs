namespace F1Constructors.Core;

public sealed record TeamDriverRow(
    string DriverId,
    string DriverName,
    int? CarNumber,
    int? Position,
    decimal Points,
    int Wins,
    string? ImageUrl = null,
    string? ShortName = null);
