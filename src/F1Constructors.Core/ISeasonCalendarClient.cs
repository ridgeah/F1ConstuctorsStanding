namespace F1Constructors.Core;

public interface ISeasonCalendarClient
{
    Task<SeasonCalendar> GetCurrentAsync(CancellationToken cancellationToken = default);

    Task<SeasonCalendar> GetAsync(int season, CancellationToken cancellationToken = default);
}
