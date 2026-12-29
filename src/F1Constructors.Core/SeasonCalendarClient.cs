using System.Net;
using System.Net.Http.Json;
using System.Text.Json;

namespace F1Constructors.Core;

public sealed class SeasonCalendarClient : ISeasonCalendarClient
{
    private const string LoadFailedMessage = "The race calendar could not be loaded.";

    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNameCaseInsensitive = true
    };

    private readonly HttpClient _httpClient;

    public SeasonCalendarClient(HttpClient httpClient)
    {
        _httpClient = httpClient;
    }

    public Task<SeasonCalendar> GetCurrentAsync(CancellationToken cancellationToken = default) =>
        FetchAsync("api/current", fallbackSeason: 0, cancellationToken);

    public Task<SeasonCalendar> GetAsync(int season, CancellationToken cancellationToken = default) =>
        FetchAsync($"api/{season}", season, cancellationToken);

    private async Task<SeasonCalendar> FetchAsync(
        string path,
        int fallbackSeason,
        CancellationToken cancellationToken)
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
                return SeasonCalendar.Empty(fallbackSeason);
            }

            if (!response.IsSuccessStatusCode)
            {
                throw new F1ApiException(LoadFailedMessage);
            }

            CalendarResponseDto? payload;
            try
            {
                payload = await response.Content.ReadFromJsonAsync<CalendarResponseDto>(
                    JsonOptions,
                    cancellationToken);
            }
            catch (Exception ex) when (ex is JsonException or NotSupportedException)
            {
                throw new F1ApiException(LoadFailedMessage, ex);
            }

            var season = payload?.Season ?? fallbackSeason;
            var rounds = (payload?.Races ?? [])
                .Where(race => race is not null)
                .Select(race => MapRace(race!))
                .OrderBy(race => race.Round)
                .ToList();
            return new SeasonCalendar(season, rounds);
        }
    }

    private static RaceWeekend MapRace(RaceDto race)
    {
        var sessions = new List<SessionTime>();
        AddSession(sessions, "Practice 1", race.Schedule?.Fp1);
        AddSession(sessions, "Practice 2", race.Schedule?.Fp2);
        AddSession(sessions, "Practice 3", race.Schedule?.Fp3);
        AddSession(sessions, "Sprint qualifying", race.Schedule?.SprintQualy);
        AddSession(sessions, "Sprint", race.Schedule?.SprintRace);
        AddSession(sessions, "Qualifying", race.Schedule?.Qualy);
        AddSession(sessions, "Race", race.Schedule?.Race);

        var hasSprint = race.Schedule?.SprintRace?.Date is not null
            || race.Schedule?.SprintQualy?.Date is not null;

        return new RaceWeekend(
            race.Round,
            race.RaceId ?? string.Empty,
            race.RaceName ?? "Unknown race",
            race.Circuit?.CircuitId ?? string.Empty,
            race.Circuit?.CircuitName ?? "Unknown circuit",
            race.Circuit?.Country ?? string.Empty,
            race.Circuit?.City ?? string.Empty,
            UtcSession.Combine(race.Schedule?.Race?.Date, race.Schedule?.Race?.Time),
            UtcSession.ParseDate(race.Schedule?.Race?.Date),
            hasSprint,
            string.IsNullOrWhiteSpace(race.Winner?.DriverId) ? null : race.Winner.DriverId,
            race.Winner is null ? null : UtcSession.DriverName(race.Winner.Name, race.Winner.Surname),
            string.IsNullOrWhiteSpace(race.TeamWinner?.TeamId) ? null : race.TeamWinner.TeamId,
            sessions);
    }

    private static void AddSession(List<SessionTime> sessions, string name, SessionDto? session)
    {
        if (session?.Date is null && session?.Time is null)
        {
            return;
        }

        sessions.Add(new SessionTime(
            name,
            UtcSession.ParseDate(session?.Date),
            UtcSession.Combine(session?.Date, session?.Time)));
    }

    private sealed class CalendarResponseDto
    {
        public int? Season { get; set; }
        public List<RaceDto?>? Races { get; set; }
    }

    private sealed class RaceDto
    {
        public string? RaceId { get; set; }
        public string? RaceName { get; set; }
        public int Round { get; set; }
        public ScheduleDto? Schedule { get; set; }
        public CircuitDto? Circuit { get; set; }
        public WinnerDto? Winner { get; set; }
        public TeamWinnerDto? TeamWinner { get; set; }
    }

    private sealed class ScheduleDto
    {
        public SessionDto? Race { get; set; }
        public SessionDto? Qualy { get; set; }
        public SessionDto? Fp1 { get; set; }
        public SessionDto? Fp2 { get; set; }
        public SessionDto? Fp3 { get; set; }
        public SessionDto? SprintQualy { get; set; }
        public SessionDto? SprintRace { get; set; }
    }

    private sealed class SessionDto
    {
        public string? Date { get; set; }
        public string? Time { get; set; }
    }

    private sealed class CircuitDto
    {
        public string? CircuitId { get; set; }
        public string? CircuitName { get; set; }
        public string? Country { get; set; }
        public string? City { get; set; }
    }

    private sealed class WinnerDto
    {
        public string? DriverId { get; set; }
        public string? Name { get; set; }
        public string? Surname { get; set; }
    }

    private sealed class TeamWinnerDto
    {
        public string? TeamId { get; set; }
    }
}
