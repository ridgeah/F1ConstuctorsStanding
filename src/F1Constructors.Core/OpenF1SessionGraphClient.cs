using System.Net;
using System.Net.Http.Headers;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace F1Constructors.Core;

public sealed class OpenF1SessionGraphClient : ISessionGraphClient
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNameCaseInsensitive = true
    };

    private readonly HttpClient _httpClient;
    private readonly OpenF1RequestLimiter _limiter;
    private readonly IDelay _delay;

    public OpenF1SessionGraphClient(HttpClient httpClient, OpenF1RequestLimiter limiter, IDelay? delay = null)
    {
        _httpClient = httpClient;
        _limiter = limiter;
        _delay = delay ?? new SystemDelay();
    }

    public Task<SessionGraphFetch<IReadOnlyList<OpenF1Meeting>>> GetMeetingsAsync(
        int year,
        CancellationToken cancellationToken = default) =>
        GetListAsync<MeetingDto, OpenF1Meeting>($"v1/meetings?year={year}", MapMeeting, cancellationToken);

    public Task<SessionGraphFetch<IReadOnlyList<OpenF1Session>>> GetSessionsAsync(
        int year,
        CancellationToken cancellationToken = default) =>
        GetListAsync<SessionDto, OpenF1Session>($"v1/sessions?year={year}", MapSession, cancellationToken);

    public Task<SessionGraphFetch<IReadOnlyList<OpenF1Driver>>> GetDriversAsync(
        int sessionKey,
        CancellationToken cancellationToken = default) =>
        GetListAsync<DriverDto, OpenF1Driver>($"v1/drivers?session_key={sessionKey}", MapDriver, cancellationToken);

    public Task<SessionGraphFetch<IReadOnlyList<OpenF1Lap>>> GetLapsAsync(
        int sessionKey,
        int? driverNumber,
        CancellationToken cancellationToken = default) =>
        GetListAsync<LapDto, OpenF1Lap>(WithDriver($"v1/laps?session_key={sessionKey}", driverNumber), MapLap, cancellationToken);

    public Task<SessionGraphFetch<IReadOnlyList<OpenF1Stint>>> GetStintsAsync(
        int sessionKey,
        int? driverNumber = null,
        CancellationToken cancellationToken = default) =>
        GetListAsync<StintDto, OpenF1Stint>(WithDriver($"v1/stints?session_key={sessionKey}", driverNumber), MapStint, cancellationToken);

    public Task<SessionGraphFetch<IReadOnlyList<OpenF1PitStop>>> GetPitStopsAsync(
        int sessionKey,
        int? driverNumber = null,
        CancellationToken cancellationToken = default) =>
        GetListAsync<PitDto, OpenF1PitStop>(WithDriver($"v1/pit?session_key={sessionKey}", driverNumber), MapPit, cancellationToken);

    private static string WithDriver(string path, int? driverNumber) =>
        driverNumber is null ? path : $"{path}&driver_number={driverNumber.Value}";

    private async Task<SessionGraphFetch<IReadOnlyList<TOut>>> GetListAsync<TDto, TOut>(
        string path,
        Func<TDto, TOut?> map,
        CancellationToken cancellationToken)
        where TDto : class
    {
        var first = await SendAsync<TDto>(path, cancellationToken).ConfigureAwait(false);
        if (first.Status == SessionGraphFetchStatus.RateLimited)
        {
            var wait = first.RetryAfter ?? TimeSpan.FromSeconds(5);
            _limiter.Pause(wait);
            await _delay.DelayAsync(wait, cancellationToken).ConfigureAwait(false);
            first = await SendAsync<TDto>(path, cancellationToken).ConfigureAwait(false);
        }

        if (first.Status != SessionGraphFetchStatus.Ok || first.Value is null)
        {
            return new SessionGraphFetch<IReadOnlyList<TOut>>(first.Status, null, first.RetryAfter);
        }

        var mapped = first.Value.Select(map).Where(item => item is not null).Cast<TOut>().ToList();
        if (mapped.Count == 0)
        {
            return new SessionGraphFetch<IReadOnlyList<TOut>>(SessionGraphFetchStatus.Empty, []);
        }

        return new SessionGraphFetch<IReadOnlyList<TOut>>(SessionGraphFetchStatus.Ok, mapped);
    }

    private Task<SessionGraphFetch<List<TDto>>> SendAsync<TDto>(string path, CancellationToken cancellationToken)
        where TDto : class =>
        _limiter.EnqueueAsync(ct => SendCoreAsync<TDto>(path, ct), OpenF1RequestPriority.Graph, cancellationToken);

    private async Task<SessionGraphFetch<List<TDto>>> SendCoreAsync<TDto>(string path, CancellationToken cancellationToken)
        where TDto : class
    {
        HttpResponseMessage response;
        try
        {
            response = await _httpClient.GetAsync(path, cancellationToken).ConfigureAwait(false);
        }
        catch (TaskCanceledException) when (!cancellationToken.IsCancellationRequested)
        {
            return new SessionGraphFetch<List<TDto>>(SessionGraphFetchStatus.Timeout, null);
        }
        catch (HttpRequestException)
        {
            return new SessionGraphFetch<List<TDto>>(SessionGraphFetchStatus.Error, null);
        }
        catch (OperationCanceledException) when (!cancellationToken.IsCancellationRequested)
        {
            return new SessionGraphFetch<List<TDto>>(SessionGraphFetchStatus.Timeout, null);
        }

        using (response)
        {
            if (response.StatusCode == HttpStatusCode.TooManyRequests)
            {
                return new SessionGraphFetch<List<TDto>>(SessionGraphFetchStatus.RateLimited, null, ReadRetryAfter(response.Headers));
            }

            if (response.StatusCode is HttpStatusCode.Unauthorized or HttpStatusCode.Forbidden)
            {
                return new SessionGraphFetch<List<TDto>>(SessionGraphFetchStatus.Unauthorised, null);
            }

            var body = await response.Content.ReadAsStringAsync(cancellationToken).ConfigureAwait(false);
            if (response.StatusCode == HttpStatusCode.NotFound)
            {
                return IsNoResults(body)
                    ? new SessionGraphFetch<List<TDto>>(SessionGraphFetchStatus.Empty, [])
                    : new SessionGraphFetch<List<TDto>>(SessionGraphFetchStatus.Error, null);
            }

            if (!response.IsSuccessStatusCode)
            {
                return new SessionGraphFetch<List<TDto>>(SessionGraphFetchStatus.Error, null);
            }

            try
            {
                var payload = JsonSerializer.Deserialize<List<TDto>>(body, JsonOptions);
                if (payload is null)
                {
                    return new SessionGraphFetch<List<TDto>>(SessionGraphFetchStatus.Error, null);
                }

                if (payload.Count == 0)
                {
                    return new SessionGraphFetch<List<TDto>>(SessionGraphFetchStatus.Empty, []);
                }

                return new SessionGraphFetch<List<TDto>>(SessionGraphFetchStatus.Ok, payload);
            }
            catch (JsonException)
            {
                return new SessionGraphFetch<List<TDto>>(SessionGraphFetchStatus.Error, null);
            }
        }
    }

    private static bool IsNoResults(string body) =>
        body.Contains("No results found.", StringComparison.OrdinalIgnoreCase);

    private static TimeSpan? ReadRetryAfter(HttpResponseHeaders headers)
    {
        if (headers.RetryAfter?.Delta is TimeSpan delta)
        {
            return delta < TimeSpan.Zero ? TimeSpan.Zero : delta;
        }

        if (headers.RetryAfter?.Date is DateTimeOffset date)
        {
            var wait = date - DateTimeOffset.UtcNow;
            return wait < TimeSpan.Zero ? TimeSpan.Zero : wait;
        }

        if (headers.TryGetValues("Retry-After", out var values)
            && int.TryParse(values.FirstOrDefault(), out var seconds)
            && seconds >= 0)
        {
            return TimeSpan.FromSeconds(seconds);
        }

        return null;
    }

    private static OpenF1Meeting? MapMeeting(MeetingDto dto) =>
        dto.MeetingKey is null
            ? null
            : new OpenF1Meeting(
                dto.MeetingKey.Value,
                dto.MeetingName,
                dto.Year,
                dto.CountryName,
                dto.Location,
                dto.CircuitShortName,
                dto.DateStart,
                dto.DateEnd,
                dto.IsCancelled == true);

    private static OpenF1Session? MapSession(SessionDto dto) =>
        dto.SessionKey is null || dto.MeetingKey is null
            ? null
            : new OpenF1Session(
                dto.SessionKey.Value,
                dto.MeetingKey.Value,
                dto.SessionName,
                dto.SessionType,
                dto.Year,
                dto.DateStart,
                dto.DateEnd,
                dto.CountryName,
                dto.Location,
                dto.CircuitShortName,
                dto.IsCancelled == true);

    private static OpenF1Driver? MapDriver(DriverDto dto) =>
        dto.DriverNumber is null
            ? null
            : new OpenF1Driver(
                dto.SessionKey,
                dto.DriverNumber.Value,
                dto.NameAcronym,
                dto.FullName,
                dto.FirstName,
                dto.LastName,
                dto.TeamName,
                dto.TeamColour);

    private static OpenF1Lap? MapLap(LapDto dto) =>
        dto.DriverNumber is null || dto.LapNumber is null
            ? null
            : new OpenF1Lap(
                dto.DriverNumber.Value,
                dto.LapNumber.Value,
                dto.DateStart,
                dto.LapDuration,
                dto.IsPitOutLap == true,
                dto.DurationSector1,
                dto.DurationSector2,
                dto.DurationSector3);

    private static OpenF1Stint? MapStint(StintDto dto) =>
        dto.DriverNumber is null || dto.StintNumber is null
            ? null
            : new OpenF1Stint(
                dto.DriverNumber.Value,
                dto.StintNumber.Value,
                dto.LapStart,
                dto.LapEnd,
                dto.Compound,
                dto.TyreAgeAtStart);

    private static OpenF1PitStop? MapPit(PitDto dto) =>
        dto.DriverNumber is null
            ? null
            : new OpenF1PitStop(
                dto.DriverNumber.Value,
                dto.LapNumber,
                dto.Date,
                dto.LaneDuration,
                dto.PitDuration,
                dto.StopDuration);

    private sealed class MeetingDto
    {
        [JsonPropertyName("meeting_key")] public int? MeetingKey { get; set; }
        [JsonPropertyName("meeting_name")] public string? MeetingName { get; set; }
        [JsonPropertyName("year")] public int? Year { get; set; }
        [JsonPropertyName("country_name")] public string? CountryName { get; set; }
        [JsonPropertyName("location")] public string? Location { get; set; }
        [JsonPropertyName("circuit_short_name")] public string? CircuitShortName { get; set; }
        [JsonPropertyName("date_start")] public DateTimeOffset? DateStart { get; set; }
        [JsonPropertyName("date_end")] public DateTimeOffset? DateEnd { get; set; }
        [JsonPropertyName("is_cancelled")] public bool? IsCancelled { get; set; }
    }

    private sealed class SessionDto
    {
        [JsonPropertyName("session_key")] public int? SessionKey { get; set; }
        [JsonPropertyName("meeting_key")] public int? MeetingKey { get; set; }
        [JsonPropertyName("session_name")] public string? SessionName { get; set; }
        [JsonPropertyName("session_type")] public string? SessionType { get; set; }
        [JsonPropertyName("year")] public int? Year { get; set; }
        [JsonPropertyName("date_start")] public DateTimeOffset? DateStart { get; set; }
        [JsonPropertyName("date_end")] public DateTimeOffset? DateEnd { get; set; }
        [JsonPropertyName("country_name")] public string? CountryName { get; set; }
        [JsonPropertyName("location")] public string? Location { get; set; }
        [JsonPropertyName("circuit_short_name")] public string? CircuitShortName { get; set; }
        [JsonPropertyName("is_cancelled")] public bool? IsCancelled { get; set; }
    }

    private sealed class DriverDto
    {
        [JsonPropertyName("session_key")] public int? SessionKey { get; set; }
        [JsonPropertyName("driver_number")] public int? DriverNumber { get; set; }
        [JsonPropertyName("name_acronym")] public string? NameAcronym { get; set; }
        [JsonPropertyName("full_name")] public string? FullName { get; set; }
        [JsonPropertyName("first_name")] public string? FirstName { get; set; }
        [JsonPropertyName("last_name")] public string? LastName { get; set; }
        [JsonPropertyName("team_name")] public string? TeamName { get; set; }
        [JsonPropertyName("team_colour")] public string? TeamColour { get; set; }
    }

    private sealed class LapDto
    {
        [JsonPropertyName("driver_number")] public int? DriverNumber { get; set; }
        [JsonPropertyName("lap_number")] public int? LapNumber { get; set; }
        [JsonPropertyName("date_start")] public DateTimeOffset? DateStart { get; set; }
        [JsonPropertyName("lap_duration")] public double? LapDuration { get; set; }
        [JsonPropertyName("is_pit_out_lap")] public bool? IsPitOutLap { get; set; }
        [JsonPropertyName("duration_sector_1")] public double? DurationSector1 { get; set; }
        [JsonPropertyName("duration_sector_2")] public double? DurationSector2 { get; set; }
        [JsonPropertyName("duration_sector_3")] public double? DurationSector3 { get; set; }
    }

    private sealed class StintDto
    {
        [JsonPropertyName("driver_number")] public int? DriverNumber { get; set; }
        [JsonPropertyName("stint_number")] public int? StintNumber { get; set; }
        [JsonPropertyName("lap_start")] public int? LapStart { get; set; }
        [JsonPropertyName("lap_end")] public int? LapEnd { get; set; }
        [JsonPropertyName("compound")] public string? Compound { get; set; }
        [JsonPropertyName("tyre_age_at_start")] public int? TyreAgeAtStart { get; set; }
    }

    private sealed class PitDto
    {
        [JsonPropertyName("driver_number")] public int? DriverNumber { get; set; }
        [JsonPropertyName("lap_number")] public int? LapNumber { get; set; }
        [JsonPropertyName("date")] public DateTimeOffset? Date { get; set; }
        [JsonPropertyName("lane_duration")] public double? LaneDuration { get; set; }
        [JsonPropertyName("pit_duration")] public double? PitDuration { get; set; }
        [JsonPropertyName("stop_duration")] public double? StopDuration { get; set; }
    }
}
