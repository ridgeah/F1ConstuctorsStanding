namespace F1Constructors.Core;

public interface ISessionGraphClient
{
    Task<SessionGraphFetch<IReadOnlyList<OpenF1Meeting>>> GetMeetingsAsync(
        int year,
        CancellationToken cancellationToken = default);

    Task<SessionGraphFetch<IReadOnlyList<OpenF1Session>>> GetSessionsAsync(
        int year,
        CancellationToken cancellationToken = default);

    Task<SessionGraphFetch<IReadOnlyList<OpenF1Driver>>> GetDriversAsync(
        int sessionKey,
        CancellationToken cancellationToken = default);

    Task<SessionGraphFetch<IReadOnlyList<OpenF1Lap>>> GetLapsAsync(
        int sessionKey,
        int? driverNumber,
        CancellationToken cancellationToken = default);

    Task<SessionGraphFetch<IReadOnlyList<OpenF1Stint>>> GetStintsAsync(
        int sessionKey,
        int? driverNumber = null,
        CancellationToken cancellationToken = default);

    Task<SessionGraphFetch<IReadOnlyList<OpenF1PitStop>>> GetPitStopsAsync(
        int sessionKey,
        int? driverNumber = null,
        CancellationToken cancellationToken = default);
}
