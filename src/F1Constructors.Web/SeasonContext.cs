using F1Constructors.Core;

namespace F1Constructors.Web;

public sealed class SeasonContext
{
    private readonly IF1Catalog _catalog;

    public SeasonContext(IF1Catalog catalog)
    {
        _catalog = catalog;
    }

    public int? SelectedSeason { get; private set; }

    public int DefaultSeason { get; private set; } = DateTime.UtcNow.Year;

    public IReadOnlyList<SeasonInfo> Seasons { get; private set; } = [];

    public event Action? Changed;

    public async Task EnsureLoadedAsync(int? querySeason)
    {
        if (Seasons.Count == 0)
        {
            try
            {
                var seasons = await _catalog.GetSeasonsAsync();
                Seasons = seasons.Value;
                DefaultSeason = await _catalog.GetDefaultSeasonAsync();
            }
            catch (Exception)
            {
                DefaultSeason = DateTime.UtcNow.Year;
                Seasons = [new SeasonInfo(DefaultSeason, DefaultSeason.ToString())];
            }
        }

        var next = querySeason is > 0 ? querySeason.Value : SelectedSeason ?? DefaultSeason;
        if (next <= 0)
        {
            next = DateTime.UtcNow.Year;
        }
        if (SelectedSeason != next)
        {
            SelectedSeason = next;
            Changed?.Invoke();
        }
        else
        {
            SelectedSeason ??= next;
        }
    }

    public void Select(int season)
    {
        SelectedSeason = season;
        Changed?.Invoke();
    }

    public string WithSeason(string path)
    {
        var season = SelectedSeason ?? DefaultSeason;
        if (season <= 0)
        {
            season = DateTime.UtcNow.Year;
        }

        var separator = path.Contains('?', StringComparison.Ordinal) ? "&" : "?";
        return $"{path}{separator}season={season}";
    }
}
