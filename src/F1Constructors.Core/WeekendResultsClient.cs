using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace F1Constructors.Core;

public sealed class WeekendResultsClient : IWeekendResultsClient
{
    private const string LoadFailedMessage = "The race weekend results could not be loaded.";

    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNameCaseInsensitive = true
    };

    private readonly HttpClient _httpClient;

    public WeekendResultsClient(HttpClient httpClient)
    {
        _httpClient = httpClient;
    }

    public Task<WeekendResults> GetAsync(
        int season,
        int round,
        CancellationToken cancellationToken = default) =>
        GetAsync(season, round, includeSprint: true, cancellationToken);

    public async Task<WeekendResults> GetAsync(
        int season,
        int round,
        bool includeSprint,
        CancellationToken cancellationToken = default)
    {
        var raceTask = FetchAsync($"api/{season}/{round}/race", cancellationToken);
        var qualyTask = FetchAsync($"api/{season}/{round}/qualy", cancellationToken);
        await Task.WhenAll(raceTask, qualyTask);

        var race = await raceTask;
        var qualy = await qualyTask;
        SessionResponseDto? sprint = null;
        SessionResponseDto? sprintQualy = null;
        if (includeSprint)
        {
            try
            {
                var sprintTask = FetchAsync($"api/{season}/{round}/sprint/race", cancellationToken);
                var sprintQualyTask = FetchAsync($"api/{season}/{round}/sprint/qualy", cancellationToken);
                await Task.WhenAll(sprintTask, sprintQualyTask);
                sprint = await sprintTask;
                sprintQualy = await sprintQualyTask;
            }
            catch (F1ApiException)
            {
                sprint = null;
                sprintQualy = null;
            }
        }

        if (race is null && qualy is null && sprint is null && sprintQualy is null)
        {
            return WeekendResults.Empty(season, round);
        }

        var header = race?.Races ?? qualy?.Races ?? sprint?.Races ?? sprintQualy?.Races;
        return new WeekendResults(
            race?.Season ?? qualy?.Season ?? season,
            header?.Round ?? round,
            header?.RaceName ?? string.Empty,
            header?.Circuit?.CircuitId ?? string.Empty,
            header?.Circuit?.CircuitName ?? string.Empty,
            MapRace(race?.Races?.Results),
            MapQualifying(qualy?.Races?.Results, sprint: false),
            MapRace(sprint?.Races?.Results),
            MapQualifying(sprintQualy?.Races?.Results, sprint: true));
    }

    private async Task<SessionResponseDto?> FetchAsync(string path, CancellationToken cancellationToken)
    {
        HttpResponseMessage response;
        try
        {
            response = await _httpClient.GetAsync(path, cancellationToken);
        }
        catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException)
        {
            throw new F1ApiException(LoadFailedMessage, ex);
        }

        using (response)
        {
            if (response.StatusCode == HttpStatusCode.NotFound)
            {
                return null;
            }

            if (!response.IsSuccessStatusCode)
            {
                throw new F1ApiException(LoadFailedMessage);
            }

            try
            {
                return await response.Content.ReadFromJsonAsync<SessionResponseDto>(JsonOptions, cancellationToken);
            }
            catch (Exception ex) when (ex is JsonException or NotSupportedException)
            {
                throw new F1ApiException(LoadFailedMessage, ex);
            }
        }
    }

    private static List<RaceResultRow> MapRace(List<SessionResultDto?>? rows)
    {
        return (rows ?? [])
            .Where(row => row is not null)
            .Select(row => row!)
            .Select(row => new RaceResultRow(
                row.Position,
                row.DriverId ?? string.Empty,
                UtcSession.DriverName(row.Driver?.Name, row.Driver?.Surname),
                row.Driver?.Number,
                row.TeamId ?? string.Empty,
                row.Team?.TeamName ?? "Unknown team",
                row.GridPosition,
                row.Points,
                string.IsNullOrWhiteSpace(row.Time) ? null : row.Time,
                string.IsNullOrWhiteSpace(row.FastLap) ? null : row.FastLap))
            .OrderBy(row => row.Position ?? int.MaxValue)
            .ToList();
    }

    private static List<QualifyingResultRow> MapQualifying(List<SessionResultDto?>? rows, bool sprint)
    {
        return (rows ?? [])
            .Where(row => row is not null)
            .Select(row => row!)
            .Select(row => new QualifyingResultRow(
                row.GridPosition,
                row.DriverId ?? string.Empty,
                UtcSession.DriverName(row.Driver?.Name, row.Driver?.Surname),
                row.Driver?.Number,
                row.TeamId ?? string.Empty,
                row.Team?.TeamName ?? "Unknown team",
                BlankToNull(sprint ? row.Sq1 : row.Q1),
                BlankToNull(sprint ? row.Sq2 : row.Q2),
                BlankToNull(sprint ? row.Sq3 : row.Q3)))
            .OrderBy(row => row.GridPosition ?? int.MaxValue)
            .ToList();
    }

    private static string? BlankToNull(string? value) =>
        string.IsNullOrWhiteSpace(value) ? null : value;

    private sealed class SessionResponseDto
    {
        public int? Season { get; set; }
        public RaceDto? Races { get; set; }
    }

    private sealed class RaceDto
    {
        public int Round { get; set; }
        public string? RaceName { get; set; }
        public CircuitDto? Circuit { get; set; }
        public List<SessionResultDto?>? Results { get; set; }
    }

    private sealed class CircuitDto
    {
        public string? CircuitId { get; set; }
        public string? CircuitName { get; set; }
    }

    private sealed class SessionResultDto
    {
        public int? Position { get; set; }
        public string? DriverId { get; set; }
        public string? TeamId { get; set; }
        public decimal Points { get; set; }
        public int? GridPosition { get; set; }
        public string? Time { get; set; }
        public string? FastLap { get; set; }
        public string? Q1 { get; set; }
        public string? Q2 { get; set; }
        public string? Q3 { get; set; }
        public string? Sq1 { get; set; }
        public string? Sq2 { get; set; }
        public string? Sq3 { get; set; }
        public DriverDto? Driver { get; set; }
        public TeamDto? Team { get; set; }
    }

    private sealed class DriverDto
    {
        public string? Name { get; set; }
        public string? Surname { get; set; }
        public int? Number { get; set; }
    }

    private sealed class TeamDto
    {
        public string? TeamName { get; set; }
    }
}
