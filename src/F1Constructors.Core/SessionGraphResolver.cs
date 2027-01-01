using System.Text.RegularExpressions;

namespace F1Constructors.Core;

public static class SessionGraphResolver
{
    public static readonly TimeSpan LivePad = TimeSpan.FromMinutes(30);

    public static SessionGraphOutcome<OpenF1Session> MatchRace(
        RaceWeekend weekend,
        IReadOnlyList<OpenF1Meeting> meetings,
        IReadOnlyList<OpenF1Session> sessions)
    {
        var meetingByKey = meetings
            .Where(item => item.MeetingKey != 0)
            .GroupBy(item => item.MeetingKey)
            .ToDictionary(group => group.Key, group => group.First());

        var candidates = sessions
            .Where(session =>
                string.Equals(session.SessionName, "Race", StringComparison.Ordinal)
                && !session.IsCancelled
                && session.DateStart is not null
                && meetingByKey.TryGetValue(session.MeetingKey, out var meeting)
                && !meeting.IsCancelled)
            .ToList();

        if (candidates.Count == 0)
        {
            return new SessionGraphOutcome<OpenF1Session>(SessionGraphStatus.NoSession, null);
        }

        List<OpenF1Session> plausible;
        if (weekend.RaceStartUtc is not null)
        {
            plausible = candidates
                .Where(session => Abs(session.DateStart!.Value - weekend.RaceStartUtc.Value) <= TimeSpan.FromHours(24))
                .ToList();
            if (plausible.Count == 0)
            {
                return new SessionGraphOutcome<OpenF1Session>(SessionGraphStatus.NoSession, null);
            }

            var best = plausible.Min(session => Abs(session.DateStart!.Value - weekend.RaceStartUtc.Value));
            plausible = plausible.Where(session => Abs(session.DateStart!.Value - weekend.RaceStartUtc.Value) == best).ToList();
        }
        else if (weekend.RaceDate is not null)
        {
            plausible = candidates
                .Where(session =>
                {
                    var utcDate = DateOnly.FromDateTime(session.DateStart!.Value.UtcDateTime);
                    return Math.Abs(utcDate.DayNumber - weekend.RaceDate.Value.DayNumber) <= 1;
                })
                .ToList();
            if (plausible.Count == 0)
            {
                return new SessionGraphOutcome<OpenF1Session>(SessionGraphStatus.NoSession, null);
            }

            var best = plausible.Min(session =>
            {
                var utcDate = DateOnly.FromDateTime(session.DateStart!.Value.UtcDateTime);
                return Math.Abs(utcDate.DayNumber - weekend.RaceDate.Value.DayNumber);
            });
            plausible = plausible.Where(session =>
            {
                var utcDate = DateOnly.FromDateTime(session.DateStart!.Value.UtcDateTime);
                return Math.Abs(utcDate.DayNumber - weekend.RaceDate.Value.DayNumber) == best;
            }).ToList();
        }
        else
        {
            return new SessionGraphOutcome<OpenF1Session>(SessionGraphStatus.NoSession, null);
        }

        if (plausible.Count == 1)
        {
            return new SessionGraphOutcome<OpenF1Session>(SessionGraphStatus.Ok, plausible[0]);
        }

        var cityTied = plausible.Where(session => CityOrCircuitMatches(weekend, session, meetingByKey.GetValueOrDefault(session.MeetingKey))).ToList();
        if (cityTied.Count == 1)
        {
            return new SessionGraphOutcome<OpenF1Session>(SessionGraphStatus.Ok, cityTied[0]);
        }

        var countryTied = (cityTied.Count > 1 ? cityTied : plausible)
            .Where(session => CountryMatches(weekend, session, meetingByKey.GetValueOrDefault(session.MeetingKey)))
            .ToList();
        if (countryTied.Count == 1)
        {
            return new SessionGraphOutcome<OpenF1Session>(SessionGraphStatus.Ok, countryTied[0]);
        }

        return new SessionGraphOutcome<OpenF1Session>(SessionGraphStatus.NoSession, null);
    }

    public static IReadOnlyList<SessionChoice> WeekendSessions(
        int meetingKey,
        IReadOnlyList<OpenF1Session> sessions,
        bool hasSprint,
        DateTimeOffset? now = null)
    {
        var clock = now ?? DateTimeOffset.UtcNow;
        var choices = new List<SessionChoice>();
        AddChoice(choices, sessions, meetingKey, "Race", "Race", clock);
        AddChoice(choices, sessions, meetingKey, "Qualifying", "Qualifying", clock);
        if (hasSprint || sessions.Any(item => item.MeetingKey == meetingKey && IsSprint(item.SessionName)))
        {
            AddChoice(choices, sessions, meetingKey, "Sprint", "Sprint", clock);
            AddChoice(choices, sessions, meetingKey, "Sprint qualifying", "Sprint Qualifying", clock, "Sprint Shootout");
        }

        return choices;
    }

    public static OpenF1Driver? MatchDriver(string? shortName, string? fullName, IReadOnlyList<OpenF1Driver> drivers)
    {
        var acronym = shortName?.Trim();
        var normalisedProfile = ImageRules.NormaliseName(fullName);
        OpenF1Driver? acronymMatch = null;
        var acronymCount = 0;
        if (!string.IsNullOrWhiteSpace(acronym))
        {
            foreach (var driver in drivers)
            {
                if (string.Equals(driver.NameAcronym?.Trim(), acronym, StringComparison.OrdinalIgnoreCase))
                {
                    acronymMatch = driver;
                    acronymCount++;
                }
            }
        }

        var nameMatches = drivers
            .Where(driver => NamesEqual(normalisedProfile, driver))
            .ToList();

        if (acronymCount == 1 && acronymMatch is not null)
        {
            var acronymName = NormalisedDriverName(acronymMatch);
            if (normalisedProfile.Length == 0 || acronymName == normalisedProfile || SharesNamePart(normalisedProfile, acronymMatch))
            {
                if (normalisedProfile.Length == 0 || acronymName == normalisedProfile)
                {
                    return acronymMatch;
                }

                if (SharesNamePart(normalisedProfile, acronymMatch))
                {
                    return acronymMatch;
                }
            }

            if (nameMatches.Count == 1)
            {
                return nameMatches[0];
            }

            return null;
        }

        if (acronymCount > 1)
        {
            return nameMatches.Count == 1 ? nameMatches[0] : null;
        }

        return nameMatches.Count == 1 ? nameMatches[0] : null;
    }

    public static SessionGraphStatus SessionAvailability(OpenF1Session session, DateTimeOffset now)
    {
        if (session.IsCancelled)
        {
            return SessionGraphStatus.NoSession;
        }

        if (session.DateStart is null)
        {
            return SessionGraphStatus.NoSession;
        }

        var liveStart = session.DateStart.Value - LivePad;
        var liveEnd = (session.DateEnd ?? session.DateStart.Value).Add(LivePad);
        if (now < liveStart)
        {
            return SessionGraphStatus.Upcoming;
        }

        if (now <= liveEnd)
        {
            return SessionGraphStatus.Live;
        }

        return SessionGraphStatus.Ok;
    }

    public static double? PitLaneSeconds(OpenF1PitStop stop) =>
        stop.LaneDuration ?? stop.PitDuration;

    public static string DisplayName(string? sessionName)
    {
        if (string.Equals(sessionName, "Sprint Shootout", StringComparison.OrdinalIgnoreCase)
            || string.Equals(sessionName, "Sprint Qualifying", StringComparison.OrdinalIgnoreCase))
        {
            return "Sprint qualifying";
        }

        return sessionName ?? string.Empty;
    }

    public static string CompoundName(string? compound)
    {
        if (string.IsNullOrWhiteSpace(compound))
        {
            return "Unknown";
        }

        return compound.Trim().ToUpperInvariant() switch
        {
            "SOFT" => "Soft",
            "MEDIUM" => "Medium",
            "HARD" => "Hard",
            "INTERMEDIATE" => "Intermediate",
            "WET" => "Wet",
            _ => "Unknown"
        };
    }

    public static string CompoundColour(string? compound) =>
        CompoundName(compound) switch
        {
            "Soft" => "#e10600",
            "Medium" => "#f0c14b",
            "Hard" => "#f4f7fb",
            "Intermediate" => "#43b548",
            "Wet" => "#4c78d0",
            _ => "#8b95a7"
        };

    public static (double Start, double End)? StintPlotInterval(int? lapStart, int? lapEnd, int? lastLap)
    {
        if (lapStart is null)
        {
            return null;
        }

        var end = lapEnd ?? lastLap;
        if (end is null)
        {
            return null;
        }

        return (lapStart.Value - 1, end.Value);
    }

    public static bool IsSlowLap(double duration, double best) =>
        best > 0 && duration > best * 1.07;

    public static string? NormaliseColour(string? colour)
    {
        if (string.IsNullOrWhiteSpace(colour))
        {
            return null;
        }

        var value = colour.Trim();
        if (value.StartsWith('#'))
        {
            value = value[1..];
        }

        return Regex.IsMatch(value, "^[0-9A-Fa-f]{6}$") ? "#" + value.ToLowerInvariant() : null;
    }

    private static void AddChoice(
        List<SessionChoice> choices,
        IReadOnlyList<OpenF1Session> sessions,
        int meetingKey,
        string display,
        string sessionName,
        DateTimeOffset now,
        string? alternateName = null)
    {
        var match = sessions.FirstOrDefault(item =>
            item.MeetingKey == meetingKey
            && (string.Equals(item.SessionName, sessionName, StringComparison.OrdinalIgnoreCase)
                || (alternateName is not null && string.Equals(item.SessionName, alternateName, StringComparison.OrdinalIgnoreCase))));
        if (match is null || match.IsCancelled)
        {
            return;
        }

        var availability = SessionAvailability(match, now);
        choices.Add(new SessionChoice(
            display,
            match,
            availability == SessionGraphStatus.Upcoming,
            availability == SessionGraphStatus.Live,
            match.IsCancelled));
    }

    private static bool IsSprint(string? name) =>
        string.Equals(name, "Sprint", StringComparison.OrdinalIgnoreCase)
        || string.Equals(name, "Sprint Qualifying", StringComparison.OrdinalIgnoreCase)
        || string.Equals(name, "Sprint Shootout", StringComparison.OrdinalIgnoreCase);

    private static bool CityOrCircuitMatches(RaceWeekend weekend, OpenF1Session session, OpenF1Meeting? meeting)
    {
        return Contains(session.CircuitShortName, weekend.CircuitName)
            || Contains(session.CircuitShortName, weekend.City)
            || Contains(session.Location, weekend.City)
            || Contains(meeting?.CircuitShortName, weekend.CircuitName)
            || Contains(meeting?.Location, weekend.City)
            || Contains(weekend.CircuitName, session.CircuitShortName)
            || Contains(weekend.City, session.Location);
    }

    private static bool CountryMatches(RaceWeekend weekend, OpenF1Session session, OpenF1Meeting? meeting) =>
        Contains(session.CountryName, weekend.Country) || Contains(meeting?.CountryName, weekend.Country);

    private static bool Contains(string? left, string? right)
    {
        var a = ImageRules.NormaliseName(left);
        var b = ImageRules.NormaliseName(right);
        return a.Length > 0 && b.Length > 0 && (a.Contains(b, StringComparison.Ordinal) || b.Contains(a, StringComparison.Ordinal));
    }

    private static bool NamesEqual(string normalisedProfile, OpenF1Driver driver) =>
        normalisedProfile.Length > 0 && NormalisedDriverName(driver) == normalisedProfile;

    private static string NormalisedDriverName(OpenF1Driver driver) =>
        ImageRules.NormaliseName(driver.FullName ?? $"{driver.FirstName} {driver.LastName}");

    private static bool SharesNamePart(string normalisedProfile, OpenF1Driver driver)
    {
        var profileParts = normalisedProfile.Split(' ', StringSplitOptions.RemoveEmptyEntries);
        var driverParts = NormalisedDriverName(driver).Split(' ', StringSplitOptions.RemoveEmptyEntries)
            .Concat(ImageRules.NormaliseName(driver.FirstName).Split(' ', StringSplitOptions.RemoveEmptyEntries))
            .Concat(ImageRules.NormaliseName(driver.LastName).Split(' ', StringSplitOptions.RemoveEmptyEntries))
            .ToHashSet(StringComparer.Ordinal);
        return profileParts.Any(driverParts.Contains);
    }

    private static TimeSpan Abs(TimeSpan value) => value < TimeSpan.Zero ? -value : value;
}
