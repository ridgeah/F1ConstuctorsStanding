namespace F1Constructors.Core.Tests;

internal static class ResultsSamplePayloads
{
    public const string AustraliaRace = """
        {
          "season": 2026,
          "races": {
            "round": 1,
            "raceId": "australian_2026",
            "raceName": "Formula 1 Qatar Airways Australian Grand Prix",
            "circuit": { "circuitId": "albert_park", "circuitName": "Albert Park Circuit", "country": "Australia", "city": "Melbourne" },
            "results": [
              {
                "position": 1,
                "driverId": "russell",
                "teamId": "mercedes",
                "points": 25,
                "gridPosition": 1,
                "time": "1:23:06.801",
                "fastLap": "1:22.670",
                "driver": { "name": "George", "surname": "Russell", "number": 63, "nationality": "Great Britain" },
                "team": { "teamName": "Mercedes Formula 1 Team" }
              },
              {
                "position": null,
                "driverId": "piastri",
                "teamId": "mclaren",
                "points": 0,
                "gridPosition": 5,
                "time": "DNF (0)",
                "fastLap": null,
                "driver": { "name": "Oscar", "surname": "Piastri", "number": 81, "nationality": "Australia" },
                "team": { "teamName": "McLaren Formula 1 Team" }
              }
            ]
          }
        }
        """;

    public const string AustraliaQualifying = """
        {
          "season": 2026,
          "races": {
            "round": 1,
            "raceName": "Formula 1 Qatar Airways Australian Grand Prix",
            "results": [
              {
                "driverId": "russell",
                "teamId": "mercedes",
                "q1": "1:19.507",
                "q2": "1:18.934",
                "q3": "1:18.518",
                "gridPosition": 1,
                "driver": { "name": "George", "surname": "Russell", "number": 63 },
                "team": { "teamName": "Mercedes Formula 1 Team" }
              },
              {
                "driverId": "max_verstappen",
                "teamId": "red_bull",
                "q1": null,
                "q2": null,
                "q3": null,
                "gridPosition": 20,
                "driver": { "name": "Max", "surname": "Verstappen", "number": 3 },
                "team": { "teamName": "Red Bull Racing" }
              }
            ]
          }
        }
        """;

    public const string ChinaSprint = """
        {
          "season": 2026,
          "races": {
            "round": 2,
            "raceName": "Formula 1 Heineken Chinese Grand Prix 2026",
            "results": [
              {
                "position": 1,
                "driverId": "russell",
                "teamId": "mercedes",
                "points": 8,
                "gridPosition": 1,
                "driver": { "name": "George", "surname": "Russell", "number": 63 },
                "team": { "teamName": "Mercedes Formula 1 Team" }
              }
            ]
          }
        }
        """;

    public const string ChinaSprintQualifying = """
        {
          "season": 2026,
          "races": {
            "round": 2,
            "results": [
              {
                "driverId": "russell",
                "teamId": "mercedes",
                "sq1": "1:33.030",
                "sq2": "1:32.241",
                "sq3": "1:31.520",
                "gridPosition": 1,
                "driver": { "name": "George", "surname": "Russell", "number": 63 },
                "team": { "teamName": "Mercedes Formula 1 Team" }
              }
            ]
          }
        }
        """;

    public const string SprintMissing = """
        { "message": "No sprint race results found for this round.", "status": 404 }
        """;
}
