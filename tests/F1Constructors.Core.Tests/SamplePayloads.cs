namespace F1Constructors.Core.Tests;

internal static class SamplePayloads
{
    public const string Season2026 = """
        {
          "api": "https://f1api.dev",
          "url": "https://f1api.dev/api/2026/constructors-championship",
          "limit": 30,
          "offset": 0,
          "total": 2,
          "season": 2026,
          "championshipId": "f1_2026",
          "constructors_championship": [
            {
              "classificationId": 932,
              "teamId": "mercedes",
              "points": 736,
              "position": 1,
              "wins": 13,
              "team": {
                "teamName": "Mercedes Formula 1 Team",
                "country": "Germany",
                "firstAppearance": 1954,
                "constructorsChampionships": 8,
                "driversChampionships": 9,
                "url": "https://en.wikipedia.org/wiki/Mercedes-Benz_in_Formula_One"
              }
            },
            {
              "classificationId": 933,
              "teamId": "ferrari",
              "points": 545,
              "position": 2,
              "wins": 2,
              "team": {
                "teamName": "Scuderia Ferrari",
                "country": "Italy",
                "firstAppearance": 1950,
                "constructorsChampionships": 16,
                "driversChampionships": 15,
                "url": "https://en.wikipedia.org/wiki/Scuderia_Ferrari"
              }
            }
          ]
        }
        """;

    public const string FractionalPoints = """
        {
          "api": "https://f1api.dev",
          "url": "https://f1api.dev/api/2021/constructors-championship",
          "limit": 30,
          "offset": 0,
          "total": 1,
          "season": 2021,
          "championshipId": "f1_2021",
          "constructors_championship": [
            {
              "classificationId": 891,
              "teamId": "mercedes",
              "points": 613.5,
              "position": 1,
              "wins": 9,
              "team": {
                "teamName": "Mercedes Formula 1 Team",
                "country": "Germany",
                "firstAppearance": 1954,
                "constructorsChampionships": 8,
                "driversChampionships": 9,
                "url": "https://en.wikipedia.org/wiki/Mercedes-Benz_in_Formula_One"
              }
            }
          ]
        }
        """;

    public const string EmptyStandings = """
        {
          "api": "https://f1api.dev",
          "url": "https://f1api.dev/api/2026/constructors-championship",
          "limit": 30,
          "offset": 0,
          "total": 0,
          "season": 2026,
          "championshipId": "f1_2026",
          "constructors_championship": []
        }
        """;

    public const string NotFound = """
        {
          "api": "https://f1api.dev",
          "url": "https://f1api.dev/api/2027/constructors-championship",
          "message": "No constructors championship found for this year. Try with other one.",
          "status": 404
        }
        """;
}
