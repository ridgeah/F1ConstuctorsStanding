namespace F1Constructors.Core;

public sealed record DriverPage(
    string DriverId,
    string DriverName,
    int? CarNumber,
    string? Nationality,
    string? Birthday,
    string? ShortName,
    string? TeamId,
    string? TeamName,
    IReadOnlyList<DriverSeasonResult> Results,
    string? ImageUrl = null)
{
    public bool IsMissing => string.IsNullOrWhiteSpace(DriverName);

    public static DriverPage Missing(string driverId) =>
        new(driverId, string.Empty, null, null, null, null, null, null, [], null);
}
