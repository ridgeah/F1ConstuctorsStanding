namespace F1Constructors.Core;

public sealed record ConstructorsChampionship(
    int Season,
    IReadOnlyList<ConstructorStanding> Standings)
{
    public bool IsEmpty => Standings.Count == 0;
}
