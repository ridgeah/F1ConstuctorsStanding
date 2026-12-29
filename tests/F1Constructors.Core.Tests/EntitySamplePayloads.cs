namespace F1Constructors.Core.Tests;

internal static class EntitySamplePayloads
{
    public const string AntonelliProfile = """
        {
          "driver": [
            {
              "driverId": "antonelli",
              "name": "Andrea",
              "surname": "Kimi Antonelli",
              "nationality": "Italy",
              "birthday": "2006-08-25",
              "number": 12,
              "shortName": "ANT"
            }
          ]
        }
        """;

    public const string AntonelliSeason = """
        {
          "season": 2026,
          "driver": {
            "driverId": "antonelli",
            "name": "Andrea",
            "surname": "Kimi Antonelli",
            "nationality": "Italy",
            "birthday": "2006-08-25",
            "number": 12,
            "shortName": "ANT"
          },
          "team": { "teamId": "mercedes", "teamName": "Mercedes Formula 1 Team" },
          "results": [
            {
              "race": { "raceId": "australian_2026", "name": "Australian Grand Prix", "round": 1, "circuit": { "circuitId": "albert_park", "name": "Albert Park Circuit" } },
              "result": { "finishingPosition": 2, "gridPosition": 2, "raceTime": "+2.974", "pointsObtained": 18 },
              "sprintResult": null
            },
            {
              "race": { "raceId": "chinese_2026", "name": "Chinese Grand Prix", "round": 2, "circuit": { "circuitId": "shanghai", "name": "Shanghai International Circuit" } },
              "result": { "finishingPosition": 1, "gridPosition": 1, "raceTime": "1:33:15.607", "pointsObtained": 25 },
              "sprintResult": { "finishingPosition": 5, "gridPosition": 2, "raceTime": "+5.688", "pointsObtained": 4 }
            }
          ]
        }
        """;

    public const string MercedesProfile = """
        {
          "team": [
            {
              "teamId": "mercedes",
              "teamName": "Mercedes Formula 1 Team",
              "teamNationality": "Germany",
              "firstAppearance": 1954,
              "constructorsChampionships": 8,
              "driversChampionships": 9
            }
          ]
        }
        """;

    public const string MercedesSeasonDrivers = """
        {
          "season": 2026,
          "team": {
            "teamId": "mercedes",
            "teamName": "Mercedes Formula 1 Team",
            "teamNationality": "Germany",
            "points": 736,
            "position": 1,
            "wins": 13
          },
          "drivers": [
            { "driver": { "driverId": "russell", "name": "George", "surname": "Russell", "number": 63, "points": 294, "position": 3, "wins": 3 } },
            { "driver": { "driverId": "antonelli", "name": "Andrea", "surname": "Kimi Antonelli", "number": 12, "points": 442, "position": 1, "wins": 10 } }
          ]
        }
        """;

    public const string AlbertPark = """
        {
          "circuit": [
            {
              "circuitId": "albert_park",
              "circuitName": "Albert Park Circuit",
              "country": "Australia",
              "city": "Melbourne",
              "circuitLength": 5278,
              "lapRecord": "1:19:813",
              "firstParticipationYear": 1996,
              "numberOfCorners": 14
            }
          ]
        }
        """;

    public const string Seasons = """
        {
          "championships": [
            { "year": 2026, "championshipName": "2026 Formula 1 World Championship" },
            { "year": 2025, "championshipName": "2025 Formula 1 World Championship" }
          ]
        }
        """;
}
