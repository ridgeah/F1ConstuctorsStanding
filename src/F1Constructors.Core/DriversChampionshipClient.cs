using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace F1Constructors.Core;

public sealed class DriversChampionshipClient : IDriversChampionshipClient
{
    private const string LoadFailedMessage = "The drivers championship could not be loaded.";
    private const int PageSize = 30;
    private const int MaxPages = 20;

    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNameCaseInsensitive = true
    };

    private readonly HttpClient _httpClient;

    public DriversChampionshipClient(HttpClient httpClient)
    {
        _httpClient = httpClient;
    }

    public async Task<DriversChampionship> GetAsync(
        int season,
        CancellationToken cancellationToken = default)
    {
        var rows = new List<StandingDto?>();
        int? seasonFromPayload = null;
        var offset = 0;

        for (var page = 0; page < MaxPages; page++)
        {
            var payload = await FetchPageAsync(season, offset, PageSize, cancellationToken);
            if (payload is null)
            {
                if (page == 0)
                {
                    return new DriversChampionship(season, []);
                }

                break;
            }

            seasonFromPayload ??= payload.Season;
            var pageRows = payload.DriversChampionship ?? [];
            rows.AddRange(pageRows);

            if (pageRows.Count < PageSize)
            {
                break;
            }

            offset += PageSize;

            if (page == MaxPages - 1)
            {
                throw new DriversChampionshipException(LoadFailedMessage);
            }
        }

        var standings = ApplyGapToLeader(MapStandings(rows));
        return new DriversChampionship(seasonFromPayload ?? season, standings);
    }

    private static List<DriverStanding> ApplyGapToLeader(List<DriverStanding> standings)
    {
        if (standings.Count == 0)
        {
            return standings;
        }

        var leaderPoints = standings[0].Points;
        return standings
            .Select(standing => standing with { GapToLeader = leaderPoints - standing.Points })
            .ToList();
    }

    private async Task<ChampionshipResponseDto?> FetchPageAsync(
        int season,
        int offset,
        int limit,
        CancellationToken cancellationToken)
    {
        HttpResponseMessage response;
        try
        {
            response = await _httpClient.GetAsync(
                $"api/{season}/drivers-championship?limit={limit}&offset={offset}",
                cancellationToken);
        }
        catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException)
        {
            throw new DriversChampionshipException(LoadFailedMessage, ex);
        }

        using (response)
        {
            if (response.StatusCode == HttpStatusCode.NotFound)
            {
                return null;
            }

            if (!response.IsSuccessStatusCode)
            {
                throw new DriversChampionshipException(LoadFailedMessage);
            }

            try
            {
                return await response.Content.ReadFromJsonAsync<ChampionshipResponseDto>(
                    JsonOptions,
                    cancellationToken);
            }
            catch (Exception ex) when (ex is JsonException or NotSupportedException)
            {
                throw new DriversChampionshipException(LoadFailedMessage, ex);
            }
        }
    }

    private static List<DriverStanding> MapStandings(IEnumerable<StandingDto?> rows)
    {
        return rows
            .Where(row => row is not null)
            .Select(row => MapStanding(row!))
            .OrderBy(standing => standing.Position)
            .ToList();
    }

    private static DriverStanding MapStanding(StandingDto row)
    {
        var givenName = row.Driver?.Name?.Trim() ?? string.Empty;
        var surname = row.Driver?.Surname?.Trim() ?? string.Empty;
        var driverName = string.Join(" ", new[] { givenName, surname }.Where(part => part.Length > 0));
        if (driverName.Length == 0)
        {
            driverName = "Unknown driver";
        }

        return new DriverStanding(
            row.Position,
            row.DriverId ?? string.Empty,
            driverName,
            row.Driver?.Number,
            row.TeamId ?? string.Empty,
            row.Team?.TeamName ?? "Unknown team",
            string.IsNullOrWhiteSpace(row.Driver?.Nationality) ? null : row.Driver.Nationality,
            row.Points,
            row.Wins,
            GapToLeader: 0,
            ImageUrl: string.IsNullOrWhiteSpace(row.Driver?.Image) ? null : row.Driver.Image,
            ShortName: string.IsNullOrWhiteSpace(row.Driver?.ShortName) ? null : row.Driver.ShortName);
    }

    private sealed class ChampionshipResponseDto
    {
        public int? Season { get; set; }

        [JsonPropertyName("drivers_championship")]
        public List<StandingDto>? DriversChampionship { get; set; }
    }

    private sealed class StandingDto
    {
        public int Position { get; set; }
        public string? DriverId { get; set; }
        public string? TeamId { get; set; }
        public decimal Points { get; set; }
        public int Wins { get; set; }
        public DriverDto? Driver { get; set; }
        public TeamDto? Team { get; set; }
    }

    private sealed class DriverDto
    {
        public string? Name { get; set; }
        public string? Surname { get; set; }
        public string? Nationality { get; set; }
        public int? Number { get; set; }
        public string? ShortName { get; set; }
        public string? Image { get; set; }
    }

    private sealed class TeamDto
    {
        public string? TeamName { get; set; }
    }
}
