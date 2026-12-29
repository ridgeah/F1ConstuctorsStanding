using System.Globalization;

namespace F1Constructors.Core;

internal static class UtcSession
{
    public static DateOnly? ParseDate(string? date)
    {
        if (string.IsNullOrWhiteSpace(date))
        {
            return null;
        }

        return DateOnly.TryParse(date, CultureInfo.InvariantCulture, DateTimeStyles.None, out var parsed)
            ? parsed
            : null;
    }

    public static DateTimeOffset? Combine(string? date, string? time)
    {
        var parsedDate = ParseDate(date);
        if (parsedDate is null || string.IsNullOrWhiteSpace(time))
        {
            return null;
        }

        var trimmed = time.Trim();
        if (trimmed.EndsWith("Z", StringComparison.OrdinalIgnoreCase))
        {
            trimmed = trimmed[..^1];
        }

        if (!TimeOnly.TryParse(trimmed, CultureInfo.InvariantCulture, DateTimeStyles.None, out var parsedTime))
        {
            return null;
        }

        return new DateTimeOffset(parsedDate.Value.ToDateTime(parsedTime), TimeSpan.Zero);
    }

    public static string DriverName(string? givenName, string? surname)
    {
        var name = string.Join(
            " ",
            new[] { givenName?.Trim(), surname?.Trim() }.Where(part => !string.IsNullOrWhiteSpace(part)));
        return name.Length == 0 ? "Unknown driver" : name;
    }
}
