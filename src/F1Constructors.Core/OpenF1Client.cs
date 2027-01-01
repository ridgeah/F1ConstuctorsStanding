using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace F1Constructors.Core;

public sealed class OpenF1Client : IOpenF1Client
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNameCaseInsensitive = true
    };

    private readonly HttpClient _httpClient;
    private readonly IClock _clock;
    private readonly IResponseCache? _cache;
    private readonly OpenF1RequestLimiter? _limiter;
    private readonly Dictionary<int, Task<SeasonHeadshots>> _inflight = [];
    private readonly object _gate = new();

    public OpenF1Client(
        HttpClient httpClient,
        IClock clock,
        IResponseCache? cache = null,
        OpenF1RequestLimiter? limiter = null)
    {
        _httpClient = httpClient;
        _clock = clock;
        _cache = cache;
        _limiter = limiter;
    }

    public async Task<IReadOnlyDictionary<string, string>> GetHeadshotsByAcronymAsync(
        int season,
        CancellationToken cancellationToken = default)
    {
        var snapshot = await LoadSeasonAsync(season, cancellationToken);
        return snapshot.ByAcronym;
    }

    public async Task<string?> FindHeadshotAsync(
        int season,
        string? shortName,
        string? fullName,
        CancellationToken cancellationToken = default)
    {
        if (season < 2023)
        {
            return null;
        }

        var snapshot = await LoadSeasonAsync(season, cancellationToken);
        if (!string.IsNullOrWhiteSpace(shortName)
            && snapshot.ByAcronym.TryGetValue(shortName.Trim().ToUpperInvariant(), out var byAcronym))
        {
            return byAcronym;
        }

        var normalised = ImageRules.NormaliseName(fullName);
        if (normalised.Length == 0)
        {
            return null;
        }

        if (snapshot.AmbiguousNames.Contains(normalised))
        {
            return null;
        }

        return snapshot.ByName.TryGetValue(normalised, out var byName) ? byName : null;
    }

    private Task<SeasonHeadshots> LoadSeasonAsync(int season, CancellationToken cancellationToken)
    {
        if (season < 2023)
        {
            return Task.FromResult(SeasonHeadshots.Empty);
        }

        lock (_gate)
        {
            if (_inflight.TryGetValue(season, out var existing))
            {
                return existing;
            }

            var task = LoadSeasonCoreAsync(season, cancellationToken);
            _inflight[season] = task;
            return task;
        }
    }

    private async Task<SeasonHeadshots> LoadSeasonCoreAsync(int season, CancellationToken cancellationToken)
    {
        try
        {
            if (_cache is not null)
            {
                var cached = await _cache.GetOrCreateAsync(
                    $"openf1:v1:{season}",
                    TimeSpan.FromHours(12),
                    ct => FetchSeasonAsync(season, ct),
                    cancellationToken);
                return cached.Value;
            }

            return await FetchSeasonAsync(season, cancellationToken);
        }
        catch (Exception)
        {
            return SeasonHeadshots.Empty;
        }
        finally
        {
            lock (_gate)
            {
                _inflight.Remove(season);
            }
        }
    }

    private async Task<SeasonHeadshots> FetchSeasonAsync(int season, CancellationToken cancellationToken)
    {
        var sessions = await GetJsonAsync<List<SessionDto>>(
            $"v1/sessions?year={season}&session_name=Race",
            cancellationToken);
        if (sessions is null || sessions.Count == 0)
        {
            return SeasonHeadshots.Empty;
        }

        var now = _clock.UtcNow;
        var latest = sessions
            .Where(session => session is not null
                && session.IsCancelled != true
                && session.DateEnd is not null
                && session.DateEnd < now
                && session.MeetingKey is not null)
            .OrderByDescending(session => session!.DateEnd)
            .FirstOrDefault();
        if (latest?.MeetingKey is null)
        {
            return SeasonHeadshots.Empty;
        }

        var drivers = await GetJsonAsync<List<DriverDto>>(
            $"v1/drivers?meeting_key={latest.MeetingKey}",
            cancellationToken);
        if (drivers is null)
        {
            return SeasonHeadshots.Empty;
        }

        var byAcronym = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        var byName = new Dictionary<string, string>(StringComparer.Ordinal);
        var ambiguous = new HashSet<string>(StringComparer.Ordinal);
        foreach (var driver in drivers)
        {
            if (driver is null || !ImageRules.IsAllowedRemoteUrl(driver.HeadshotUrl))
            {
                continue;
            }

            var acronym = driver.NameAcronym?.Trim();
            if (!string.IsNullOrWhiteSpace(acronym) && !byAcronym.ContainsKey(acronym))
            {
                byAcronym[acronym] = driver.HeadshotUrl!;
            }

            var fullName = ImageRules.NormaliseName(driver.FullName ?? $"{driver.FirstName} {driver.LastName}");
            if (fullName.Length == 0)
            {
                continue;
            }

            if (byName.ContainsKey(fullName) && byName[fullName] != driver.HeadshotUrl)
            {
                ambiguous.Add(fullName);
                byName.Remove(fullName);
            }
            else if (!ambiguous.Contains(fullName))
            {
                byName[fullName] = driver.HeadshotUrl!;
            }
        }

        return new SeasonHeadshots(byAcronym, byName, ambiguous);
    }

    private async Task<T?> GetJsonAsync<T>(string path, CancellationToken cancellationToken)
        where T : class
    {
        HttpResponseMessage response;
        try
        {
            if (_limiter is null)
            {
                response = await SendHeadshotAsync(path, cancellationToken);
            }
            else
            {
                response = await _limiter.EnqueueAsync(
                    ct => SendHeadshotAsync(path, ct),
                    OpenF1RequestPriority.Headshot,
                    cancellationToken);
            }
        }
        catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException or OperationCanceledException)
        {
            return null;
        }

        using (response)
        {
            if (response.StatusCode is HttpStatusCode.NotFound or HttpStatusCode.TooManyRequests
                || !response.IsSuccessStatusCode)
            {
                return null;
            }

            try
            {
                return await response.Content.ReadFromJsonAsync<T>(JsonOptions, cancellationToken);
            }
            catch (Exception ex) when (ex is JsonException or NotSupportedException or TaskCanceledException)
            {
                return null;
            }
        }
    }

    private async Task<HttpResponseMessage> SendHeadshotAsync(string path, CancellationToken cancellationToken)
    {
        using var timeout = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        timeout.CancelAfter(TimeSpan.FromSeconds(5));
        return await _httpClient.GetAsync(path, timeout.Token);
    }

    public sealed record SeasonHeadshots(
        IReadOnlyDictionary<string, string> ByAcronym,
        IReadOnlyDictionary<string, string> ByName,
        IReadOnlySet<string> AmbiguousNames)
    {
        public static SeasonHeadshots Empty { get; } = new(
            new Dictionary<string, string>(),
            new Dictionary<string, string>(),
            new HashSet<string>());
    }

    private sealed class SessionDto
    {
        [JsonPropertyName("meeting_key")]
        public int? MeetingKey { get; set; }

        [JsonPropertyName("date_end")]
        public DateTimeOffset? DateEnd { get; set; }

        [JsonPropertyName("is_cancelled")]
        public bool? IsCancelled { get; set; }
    }

    private sealed class DriverDto
    {
        [JsonPropertyName("name_acronym")]
        public string? NameAcronym { get; set; }

        [JsonPropertyName("headshot_url")]
        public string? HeadshotUrl { get; set; }

        [JsonPropertyName("full_name")]
        public string? FullName { get; set; }

        [JsonPropertyName("first_name")]
        public string? FirstName { get; set; }

        [JsonPropertyName("last_name")]
        public string? LastName { get; set; }
    }
}
