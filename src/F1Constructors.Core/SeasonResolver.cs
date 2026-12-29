namespace F1Constructors.Core;

public static class SeasonResolver
{
    public static int Resolve(DateTimeOffset now, SeasonCalendar current, SeasonCalendar? nextSeason)
    {
        if (current.NextRace(now) is not null)
        {
            return current.Season;
        }

        if (nextSeason is { IsEmpty: false })
        {
            return nextSeason.Season;
        }

        return current.Season;
    }
}
