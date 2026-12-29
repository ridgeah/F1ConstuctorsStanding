namespace F1Constructors.Core;

public sealed record ConstructorStanding(
    int Position,
    string TeamId,
    string TeamName,
    string? Country,
    decimal Points,
    int Wins);
