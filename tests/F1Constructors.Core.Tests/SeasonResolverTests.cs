using F1Constructors.Core;

namespace F1Constructors.Core.Tests;

public class SeasonResolverTests
{
    [Fact]
    public void Resolve_stays_on_current_season_while_a_race_is_still_ahead()
    {
        var now = new DateTimeOffset(2026, 6, 1, 0, 0, 0, TimeSpan.Zero);
        var current = Calendar(2026, Race(1, "2026-03-08T04:00:00Z", winner: true), Race(8, "2026-06-28T13:00:00Z"));

        var season = SeasonResolver.Resolve(now, current, nextSeason: null);

        Assert.Equal(2026, season);
    }

    [Fact]
    public void Resolve_stays_on_completed_season_when_next_year_is_unpublished()
    {
        var now = new DateTimeOffset(2026, 12, 29, 11, 0, 0, TimeSpan.Zero);
        var current = Calendar(2026, Race(23, "2026-12-06T13:00:00Z", winner: true));

        var season = SeasonResolver.Resolve(now, current, nextSeason: SeasonCalendar.Empty(2027));

        Assert.Equal(2026, season);
    }

    [Fact]
    public void Resolve_rolls_over_when_current_season_is_complete_and_next_calendar_exists()
    {
        var now = new DateTimeOffset(2026, 12, 29, 11, 0, 0, TimeSpan.Zero);
        var current = Calendar(2026, Race(23, "2026-12-06T13:00:00Z", winner: true));
        var next = Calendar(2027, Race(1, "2027-03-07T04:00:00Z"));

        var season = SeasonResolver.Resolve(now, current, next);

        Assert.Equal(2027, season);
    }

    [Fact]
    public void Resolve_treats_a_future_round_with_no_start_time_as_still_upcoming()
    {
        var now = new DateTimeOffset(2026, 10, 1, 0, 0, 0, TimeSpan.Zero);
        var current = new SeasonCalendar(2026, [
            new RaceWeekend(
                16,
                "bahrain_2026",
                "Bahrain Grand Prix",
                "sepang",
                "Sepang",
                "Malaysia",
                "Kuala Lumpur",
                null,
                new DateOnly(2026, 10, 4),
                false,
                null,
                null,
                null,
                [])
        ]);

        var season = SeasonResolver.Resolve(now, current, nextSeason: SeasonCalendar.Empty(2027));

        Assert.Equal(2026, season);
        Assert.NotNull(current.NextRace(now));
    }

    [Fact]
    public void Resolve_uses_next_season_before_it_has_results()
    {
        var now = new DateTimeOffset(2027, 2, 1, 0, 0, 0, TimeSpan.Zero);
        var current = Calendar(2026, Race(23, "2026-12-06T13:00:00Z", winner: true));
        var next = Calendar(2027, Race(1, "2027-03-07T04:00:00Z"));

        var season = SeasonResolver.Resolve(now, current, next);

        Assert.Equal(2027, season);
    }

    private static SeasonCalendar Calendar(int season, params RaceWeekend[] rounds) =>
        new(season, rounds);

    private static RaceWeekend Race(int round, string startUtc, bool winner = false) =>
        new(
            round,
            $"race_{round}",
            $"Round {round}",
            "circuit",
            "Circuit",
            "Country",
            "City",
            DateTimeOffset.Parse(startUtc),
            DateOnly.FromDateTime(DateTimeOffset.Parse(startUtc).UtcDateTime),
            HasSprint: false,
            WinnerDriverId: winner ? "winner" : null,
            WinnerName: winner ? "Winner" : null,
            WinnerTeamId: winner ? "team" : null,
            Sessions: []);
}
