namespace F1Constructors.Core.Tests;

internal static class CalendarSamplePayloads
{
    public const string Season2026TwoRounds = """
        {
          "season": 2026,
          "races": [
            {
              "raceId": "australian_2026",
              "raceName": "Formula 1 Qatar Airways Australian Grand Prix",
              "round": 1,
              "schedule": {
                "race": { "date": "2026-03-08", "time": "04:00:00Z" },
                "qualy": { "date": "2026-03-07", "time": "05:00:00Z" },
                "fp1": { "date": "2026-03-06", "time": "01:30:00Z" },
                "fp2": { "date": "2026-03-06", "time": "05:00:00Z" },
                "fp3": { "date": "2026-03-07", "time": "01:30:00Z" },
                "sprintQualy": { "date": null, "time": null },
                "sprintRace": { "date": null, "time": null }
              },
              "circuit": {
                "circuitId": "albert_park",
                "circuitName": "Albert Park Circuit",
                "country": "Australia",
                "city": "Melbourne"
              },
              "winner": {
                "driverId": "russell",
                "name": "George",
                "surname": "Russell"
              },
              "teamWinner": { "teamId": "mercedes", "teamName": "Mercedes Formula 1 Team" }
            },
            {
              "raceId": "chinese_2026",
              "raceName": "Formula 1 Heineken Chinese Grand Prix 2026",
              "round": 2,
              "schedule": {
                "race": { "date": "2026-03-15", "time": "07:00:00Z" },
                "qualy": { "date": "2026-03-14", "time": "07:00:00Z" },
                "fp1": { "date": "2026-03-13", "time": "03:30:00Z" },
                "fp2": { "date": null, "time": null },
                "fp3": { "date": null, "time": null },
                "sprintQualy": { "date": "2026-03-13", "time": "07:30:00Z" },
                "sprintRace": { "date": "2026-03-14", "time": "03:00:00Z" }
              },
              "circuit": {
                "circuitId": "shanghai",
                "circuitName": "Shanghai International Circuit",
                "country": "China",
                "city": "Shanghai"
              },
              "winner": {
                "driverId": "antonelli",
                "name": "Andrea",
                "surname": "Kimi Antonelli"
              },
              "teamWinner": { "teamId": "mercedes" }
            },
            {
              "raceId": "bahrain_2026",
              "raceName": "Formula 1 Gulf Air Bahrain Grand Prix in Malaysia 2026",
              "round": 16,
              "schedule": {
                "race": { "date": "2026-10-04", "time": null },
                "qualy": { "date": "2026-10-03", "time": null },
                "fp1": { "date": "2026-10-02", "time": null },
                "fp2": { "date": "2026-10-02", "time": null },
                "fp3": { "date": "2026-10-03", "time": null },
                "sprintQualy": { "date": null, "time": null },
                "sprintRace": { "date": null, "time": null }
              },
              "circuit": {
                "circuitId": "sepang",
                "circuitName": "Sepang International Circuit",
                "country": "Malaysia",
                "city": "Kuala Lumpur"
              },
              "winner": {
                "driverId": "max_verstappen",
                "name": "Max",
                "surname": "Verstappen"
              },
              "teamWinner": { "teamId": "red_bull" }
            }
          ]
        }
        """;

    public const string Current2026 = Season2026TwoRounds;

    public const string NotFound = """
        {
          "api": "https://f1api.dev",
          "url": "https://f1api.dev/api/2027",
          "message": "No seasons found for this year, try with another one.",
          "status": 404
        }
        """;
}
