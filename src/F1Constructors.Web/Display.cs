using System.Globalization;
using F1Constructors.Core;

namespace F1Constructors.Web;

internal static class Display
{
    public static string Points(decimal points) =>
        points % 1 == 0 ? points.ToString("0", CultureInfo.InvariantCulture) : points.ToString("0.0", CultureInfo.InvariantCulture);

    public static string LocalTime(DateTimeOffset? utc, DateOnly? date)
    {
        if (utc is not null)
        {
            var local = utc.Value.ToLocalTime();
            return local.ToString("ddd d MMM yyyy, HH:mm", CultureInfo.CurrentCulture);
        }

        if (date is not null)
        {
            return date.Value.ToString("ddd d MMM yyyy", CultureInfo.CurrentCulture) + " · time TBC";
        }

        return "Time TBC";
    }

    public static string Countdown(DateTimeOffset target, DateTimeOffset now)
    {
        var remaining = target - now;
        if (remaining <= TimeSpan.Zero)
        {
            return "Started";
        }

        if (remaining.TotalDays >= 1)
        {
            return $"{(int)remaining.TotalDays}d {remaining.Hours}h {remaining.Minutes}m";
        }

        return $"{remaining.Hours}h {remaining.Minutes}m {remaining.Seconds}s";
    }

    public static string Position(int? position) => position is null ? "DNF" : position.Value.ToString(CultureInfo.InvariantCulture);

    public static string TeamClass(string teamId) =>
        string.IsNullOrWhiteSpace(teamId) ? "team-row" : $"team-row team-{teamId}";

    public static string LapRecord(string? record)
    {
        if (string.IsNullOrWhiteSpace(record))
        {
            return "—";
        }

        var parts = record.Split(':');
        return parts.Length == 3 ? $"{parts[0]}:{parts[1]}.{parts[2]}" : record;
    }

    public static int? ParseSeason(string? value) =>
        int.TryParse(value, out var season) && season > 0 ? season : null;
}
