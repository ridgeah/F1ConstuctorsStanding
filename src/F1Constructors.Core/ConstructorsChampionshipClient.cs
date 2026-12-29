using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace F1Constructors.Core;

public sealed class ConstructorsChampionshipClient : IConstructorsChampionshipClient
{
    private const string LoadFailedMessage = "The constructors championship could not be loaded.";

    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNameCaseInsensitive = true
    };

    private readonly HttpClient _httpClient;

    public ConstructorsChampionshipClient(HttpClient httpClient)
    {
        _httpClient = httpClient;
    }

    public async Task<ConstructorsChampionship> GetAsync(
        int season,
        CancellationToken cancellationToken = default)
    {
        HttpResponseMessage response;
        try
        {
            response = await _httpClient.GetAsync(
                $"api/{season}/constructors-championship",
                cancellationToken);
        }
        catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException)
        {
            throw new ConstructorsChampionshipException(LoadFailedMessage, ex);
        }

        using (response)
        {
            if (response.StatusCode == HttpStatusCode.NotFound)
            {
                return new ConstructorsChampionship(season, []);
            }

            if (!response.IsSuccessStatusCode)
            {
                throw new ConstructorsChampionshipException(LoadFailedMessage);
            }

            ChampionshipResponseDto? payload;
            try
            {
                payload = await response.Content.ReadFromJsonAsync<ChampionshipResponseDto>(
                    JsonOptions,
                    cancellationToken);
            }
            catch (Exception ex) when (ex is JsonException or NotSupportedException)
            {
                throw new ConstructorsChampionshipException(LoadFailedMessage, ex);
            }

            var rows = payload?.ConstructorsChampionship ?? [];
            var standings = rows
                .Where(row => row is not null)
                .Select(row => MapStanding(row!))
                .OrderBy(standing => standing.Position)
                .ToList();
            return new ConstructorsChampionship(payload?.Season ?? season, standings);
        }
    }

    private static ConstructorStanding MapStanding(StandingDto row)
    {
        return new ConstructorStanding(
            row.Position,
            row.TeamId ?? string.Empty,
            row.Team?.TeamName ?? "Unknown team",
            string.IsNullOrWhiteSpace(row.Team?.Country) ? null : row.Team.Country,
            row.Points,
            row.Wins);
    }

    private sealed class ChampionshipResponseDto
    {
        public int? Season { get; set; }

        [JsonPropertyName("constructors_championship")]
        public List<StandingDto>? ConstructorsChampionship { get; set; }
    }

    private sealed class StandingDto
    {
        public int Position { get; set; }
        public string? TeamId { get; set; }
        public decimal Points { get; set; }
        public int Wins { get; set; }
        public TeamDto? Team { get; set; }
    }

    private sealed class TeamDto
    {
        public string? TeamName { get; set; }
        public string? Country { get; set; }
    }
}
