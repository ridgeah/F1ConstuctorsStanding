using System.Net;
using System.Net.Http.Json;
using System.Text.Json;

namespace F1Constructors.Core;

public sealed class EntityClient : IEntityClient
{
    private const string LoadFailedMessage = "The requested profile could not be loaded.";

    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNameCaseInsensitive = true
    };

    private readonly HttpClient _httpClient;

    public EntityClient(HttpClient httpClient)
    {
        _httpClient = httpClient;
    }

    public async Task<DriverPage> GetDriverAsync(
        int season,
        string driverId,
        CancellationToken cancellationToken = default)
    {
        var profile = await FetchAsync<DriverProfileResponseDto>($"api/drivers/{driverId}", cancellationToken);
        var driver = profile?.Driver?.FirstOrDefault(item => item is not null);
        if (driver is null)
        {
            return DriverPage.Missing(driverId);
        }

        var seasonPayload = await FetchAsync<DriverSeasonResponseDto>(
            $"api/{season}/drivers/{driverId}",
            cancellationToken);

        var results = (seasonPayload?.Results ?? [])
            .Where(row => row?.Race is not null)
            .Select(row => new DriverSeasonResult(
                row!.Race!.Round,
                row.Race.Name ?? "Unknown race",
                row.Race.Circuit?.CircuitId ?? string.Empty,
                row.Race.Circuit?.Name ?? string.Empty,
                row.Result?.FinishingPosition,
                row.Result?.GridPosition,
                row.Result?.PointsObtained ?? 0,
                row.Result?.RaceTime,
                row.SprintResult?.FinishingPosition,
                row.SprintResult?.PointsObtained))
            .OrderBy(row => row.Round)
            .ToList();

        return new DriverPage(
            driver.DriverId ?? driverId,
            UtcSession.DriverName(driver.Name, driver.Surname),
            driver.Number,
            driver.Nationality,
            driver.Birthday,
            driver.ShortName,
            seasonPayload?.Team?.TeamId,
            seasonPayload?.Team?.TeamName,
            results,
            string.IsNullOrWhiteSpace(driver.Image) ? null : driver.Image);
    }

    public async Task<TeamPage> GetTeamAsync(
        int season,
        string teamId,
        CancellationToken cancellationToken = default)
    {
        var profile = await FetchAsync<TeamProfileResponseDto>($"api/teams/{teamId}", cancellationToken);
        var team = profile?.Team?.FirstOrDefault(item => item is not null);
        if (team is null)
        {
            return TeamPage.Missing(teamId);
        }

        var seasonPayload = await FetchAsync<TeamSeasonResponseDto>(
            $"api/{season}/teams/{teamId}/drivers",
            cancellationToken);

        var drivers = (seasonPayload?.Drivers ?? [])
            .Where(row => row?.Driver is not null)
            .Select(row => new TeamDriverRow(
                row!.Driver!.DriverId ?? string.Empty,
                UtcSession.DriverName(row.Driver.Name, row.Driver.Surname),
                row.Driver.Number,
                row.Driver.Position,
                row.Driver.Points,
                row.Driver.Wins,
                string.IsNullOrWhiteSpace(row.Driver.Image) ? null : row.Driver.Image,
                string.IsNullOrWhiteSpace(row.Driver.ShortName) ? null : row.Driver.ShortName))
            .OrderBy(row => row.Position ?? int.MaxValue)
            .ToList();

        return new TeamPage(
            team.TeamId ?? teamId,
            team.TeamName ?? "Unknown team",
            team.TeamNationality,
            team.FirstAppearance,
            team.ConstructorsChampionships,
            team.DriversChampionships,
            seasonPayload?.Team?.Position,
            seasonPayload?.Team?.Points,
            seasonPayload?.Team?.Wins,
            drivers);
    }

    public async Task<CircuitPage> GetCircuitAsync(
        string circuitId,
        CancellationToken cancellationToken = default)
    {
        var profile = await FetchAsync<CircuitProfileResponseDto>($"api/circuits/{circuitId}", cancellationToken);
        var circuit = profile?.Circuit?.FirstOrDefault(item => item is not null);
        if (circuit is null)
        {
            return CircuitPage.Missing(circuitId);
        }

        return new CircuitPage(
            circuit.CircuitId ?? circuitId,
            circuit.CircuitName ?? "Unknown circuit",
            circuit.Country,
            circuit.City,
            circuit.CircuitLength,
            circuit.NumberOfCorners,
            circuit.LapRecord,
            circuit.FirstParticipationYear);
    }

    private async Task<T?> FetchAsync<T>(string path, CancellationToken cancellationToken)
        where T : class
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
                return await response.Content.ReadFromJsonAsync<T>(JsonOptions, cancellationToken);
            }
            catch (Exception ex) when (ex is JsonException or NotSupportedException)
            {
                throw new F1ApiException(LoadFailedMessage, ex);
            }
        }
    }

    private sealed class DriverProfileResponseDto
    {
        public List<DriverDto?>? Driver { get; set; }
    }

    private sealed class DriverSeasonResponseDto
    {
        public DriverDto? Driver { get; set; }
        public TeamDto? Team { get; set; }
        public List<DriverSeasonRowDto?>? Results { get; set; }
    }

    private sealed class DriverSeasonRowDto
    {
        public DriverRaceDto? Race { get; set; }
        public DriverRaceResultDto? Result { get; set; }
        public DriverRaceResultDto? SprintResult { get; set; }
    }

    private sealed class DriverRaceDto
    {
        public int Round { get; set; }
        public string? Name { get; set; }
        public DriverCircuitDto? Circuit { get; set; }
    }

    private sealed class DriverCircuitDto
    {
        public string? CircuitId { get; set; }
        public string? Name { get; set; }
    }

    private sealed class DriverRaceResultDto
    {
        public int? FinishingPosition { get; set; }
        public int? GridPosition { get; set; }
        public string? RaceTime { get; set; }
        public decimal PointsObtained { get; set; }
    }

    private sealed class DriverDto
    {
        public string? DriverId { get; set; }
        public string? Name { get; set; }
        public string? Surname { get; set; }
        public string? Nationality { get; set; }
        public string? Birthday { get; set; }
        public int? Number { get; set; }
        public string? ShortName { get; set; }
        public string? Image { get; set; }
        public int? Position { get; set; }
        public decimal Points { get; set; }
        public int Wins { get; set; }
    }

    private sealed class TeamProfileResponseDto
    {
        public List<TeamDto?>? Team { get; set; }
    }

    private sealed class TeamSeasonResponseDto
    {
        public TeamDto? Team { get; set; }
        public List<TeamDriverDto?>? Drivers { get; set; }
    }

    private sealed class TeamDriverDto
    {
        public DriverDto? Driver { get; set; }
    }

    private sealed class TeamDto
    {
        public string? TeamId { get; set; }
        public string? TeamName { get; set; }
        public string? TeamNationality { get; set; }
        public int? FirstAppearance { get; set; }
        public int? ConstructorsChampionships { get; set; }
        public int? DriversChampionships { get; set; }
        public int? Position { get; set; }
        public decimal? Points { get; set; }
        public int? Wins { get; set; }
    }

    private sealed class CircuitProfileResponseDto
    {
        public List<CircuitDto?>? Circuit { get; set; }
    }

    private sealed class CircuitDto
    {
        public string? CircuitId { get; set; }
        public string? CircuitName { get; set; }
        public string? Country { get; set; }
        public string? City { get; set; }
        public int? CircuitLength { get; set; }
        public string? LapRecord { get; set; }
        public int? FirstParticipationYear { get; set; }
        public int? NumberOfCorners { get; set; }
    }
}
