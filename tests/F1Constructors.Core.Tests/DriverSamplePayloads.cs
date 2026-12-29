namespace F1Constructors.Core.Tests;

internal static class DriverSamplePayloads
{
    public const string Season2026 = """
        {
          "api": "https://f1api.dev",
          "url": "https://f1api.dev/api/2026/drivers-championship",
          "limit": 30,
          "offset": 0,
          "total": 2,
          "season": 2026,
          "championshipId": "f1_2026",
          "drivers_championship": [
            {
              "classificationId": 3430,
              "driverId": "antonelli",
              "teamId": "mercedes",
              "points": 442,
              "position": 1,
              "wins": 10,
              "driver": {
                "name": "Andrea",
                "surname": "Kimi Antonelli",
                "nationality": "Italy",
                "birthday": "2006-08-25",
                "number": 12,
                "shortName": "ANT"
              },
              "team": {
                "teamId": "mercedes",
                "teamName": "Mercedes Formula 1 Team",
                "country": "Germany"
              }
            },
            {
              "classificationId": 3431,
              "driverId": "max_verstappen",
              "teamId": "red_bull",
              "points": 341,
              "position": 2,
              "wins": 5,
              "driver": {
                "name": "Max",
                "surname": "Verstappen",
                "nationality": "Netherlands",
                "number": 3,
                "shortName": "VER"
              },
              "team": {
                "teamId": "red_bull",
                "teamName": "Red Bull Racing",
                "country": "Austria"
              }
            }
          ]
        }
        """;

    public const string FractionalPoints = """
        {
          "api": "https://f1api.dev",
          "url": "https://f1api.dev/api/2021/drivers-championship",
          "limit": 30,
          "offset": 0,
          "total": 1,
          "season": 2021,
          "championshipId": "f1_2021",
          "drivers_championship": [
            {
              "driverId": "max_verstappen",
              "teamId": "red_bull",
              "points": 395.5,
              "position": 1,
              "wins": 10,
              "driver": {
                "name": "Max",
                "surname": "Verstappen",
                "nationality": "Netherlands",
                "number": 33
              },
              "team": {
                "teamId": "red_bull",
                "teamName": "Red Bull Racing",
                "country": "Austria"
              }
            }
          ]
        }
        """;

    public const string EmptyStandings = """
        {
          "api": "https://f1api.dev",
          "url": "https://f1api.dev/api/2026/drivers-championship",
          "limit": 30,
          "offset": 0,
          "total": 0,
          "season": 2026,
          "championshipId": "f1_2026",
          "drivers_championship": []
        }
        """;

    public const string NotFound = """
        {
          "api": "https://f1api.dev",
          "url": "https://f1api.dev/api/2027/drivers-championship",
          "message": "No drivers championship found for this year.",
          "status": 404
        }
        """;

    public const string MissingNumber = """
        {
          "season": 2026,
          "limit": 30,
          "offset": 0,
          "total": 1,
          "drivers_championship": [
            {
              "driverId": "hirakawa",
              "teamId": "haas",
              "points": 1,
              "position": 21,
              "wins": 0,
              "driver": {
                "name": "Ryo",
                "surname": "Hirakawa",
                "nationality": "Japan",
                "number": null
              },
              "team": {
                "teamId": "haas",
                "teamName": "Haas F1 Team",
                "country": "United States"
              }
            }
          ]
        }
        """;

    public static string Page(int offset, int limit, params string[] rows) =>
        $$"""
        {
          "season": 2026,
          "limit": {{limit}},
          "offset": {{offset}},
          "total": {{rows.Length}},
          "drivers_championship": [
            {{string.Join(",\n", rows)}}
          ]
        }
        """;

    public static string Row(
        int position,
        string driverId,
        string name,
        string surname,
        int? number,
        string nationality,
        string teamId,
        string teamName,
        decimal points,
        int wins) =>
        $$"""
            {
              "driverId": "{{driverId}}",
              "teamId": "{{teamId}}",
              "points": {{points.ToString(System.Globalization.CultureInfo.InvariantCulture)}},
              "position": {{position}},
              "wins": {{wins}},
              "driver": {
                "name": "{{name}}",
                "surname": "{{surname}}",
                "nationality": "{{nationality}}",
                "number": {{(number is null ? "null" : number.Value.ToString())}}
              },
              "team": {
                "teamId": "{{teamId}}",
                "teamName": "{{teamName}}"
              }
            }
        """;
}
