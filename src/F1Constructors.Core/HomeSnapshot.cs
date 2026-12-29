namespace F1Constructors.Core;

public sealed record HomeSnapshot(
    int DefaultSeason,
    int SelectedSeason,
    int ChampionshipSeason,
    bool ChampionshipsFromPreviousSeason,
    RaceWeekend? NextRace,
    int? NextRaceSeason,
    RaceWeekend? LatestResult,
    int? LatestResultSeason,
    IReadOnlyList<DriverStanding> TopDrivers,
    IReadOnlyList<ConstructorStanding> TopConstructors,
    bool IsOffSeason);
