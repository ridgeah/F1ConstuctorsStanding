using System.Net;
using System.Net.Http.Json;
using System.Text.Json;

namespace F1Constructors.Core;

public sealed class SeasonsClient : ISeasonsClient
{
    private const string LoadFailedMessage = "The season list could not be loaded.";

    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNameCaseInsensitive = true
    };

    private readonly HttpClient _httpClient;

    public SeasonsClient(HttpClient httpClient)
    {
        _httpClient = httpClient;
    }

    public async Task<IReadOnlyList<SeasonInfo>> GetAsync(CancellationToken cancellationToken = default)
    {
        HttpResponseMessage response;
        try
        {
            response = await _httpClient.GetAsync("api/seasons?limit=100", cancellationToken);
        }
        catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException)
        {
            throw new F1ApiException(LoadFailedMessage, ex);
        }

        using (response)
        {
            if (response.StatusCode == HttpStatusCode.NotFound)
            {
                return [];
            }

            if (!response.IsSuccessStatusCode)
            {
                throw new F1ApiException(LoadFailedMessage);
            }

            SeasonsResponseDto? payload;
            try
            {
                payload = await response.Content.ReadFromJsonAsync<SeasonsResponseDto>(JsonOptions, cancellationToken);
            }
            catch (Exception ex) when (ex is JsonException or NotSupportedException)
            {
                throw new F1ApiException(LoadFailedMessage, ex);
            }

            return (payload?.Championships ?? [])
                .Where(item => item is not null)
                .Select(item => new SeasonInfo(item!.Year, item.ChampionshipName ?? item.Year.ToString()))
                .OrderByDescending(item => item.Year)
                .ToList();
        }
    }

    private sealed class SeasonsResponseDto
    {
        public List<SeasonDto?>? Championships { get; set; }
    }

    private sealed class SeasonDto
    {
        public int Year { get; set; }
        public string? ChampionshipName { get; set; }
    }
}
