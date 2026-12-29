namespace F1Constructors.Core;

public sealed record DriversChampionship(
    int Season,
    IReadOnlyList<DriverStanding> Standings)
{
    public bool IsEmpty => Standings.Count == 0;
}
