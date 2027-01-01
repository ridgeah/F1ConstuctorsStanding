using F1Constructors.Core;

namespace F1Constructors.Web;

public sealed class MediaService
{
    private readonly HttpClient _http;
    private readonly IF1Catalog _catalog;
    private readonly IOpenF1Client _openF1;
    private Task<MediaManifest>? _manifest;

    public MediaService(HttpClient http, IF1Catalog catalog, IOpenF1Client openF1)
    {
        _http = http;
        _catalog = catalog;
        _openF1 = openF1;
    }

    public Task<MediaManifest> GetManifestAsync() => _manifest ??= LoadManifestAsync();

    public async Task<ResolvedImage> ResolveDriverAsync(
        string driverId,
        int season,
        string? knownImageUrl = null,
        string? shortName = null,
        string? driverName = null,
        CancellationToken cancellationToken = default)
    {
        var manifest = await GetManifestAsync();
        var local = manifest.FindDriver(driverId, season);
        if (local?.Src is not null)
        {
            return ImageSelection.SelectDriver(local, null, null, remoteEnabled: false);
        }

        if (!manifest.RemoteDriverImages)
        {
            return ImageSelection.SelectDriver(null, null, null, remoteEnabled: false);
        }

        string? openF1 = null;
        if (season >= 2023)
        {
            try
            {
                var acronym = shortName;
                var name = driverName;
                var image = knownImageUrl;
                if (string.IsNullOrWhiteSpace(acronym) || string.IsNullOrWhiteSpace(image))
                {
                    var standing = await FindStandingAsync(season, driverId, cancellationToken);
                    acronym ??= standing?.ShortName;
                    name ??= standing?.DriverName;
                    image ??= standing?.ImageUrl;
                }

                openF1 = await _openF1.FindHeadshotAsync(season, acronym, name, cancellationToken);
                knownImageUrl ??= image;
            }
            catch (Exception)
            {
                openF1 = null;
            }
        }

        if (string.IsNullOrWhiteSpace(knownImageUrl))
        {
            var standing = await FindStandingAsync(season, driverId, cancellationToken);
            knownImageUrl = standing?.ImageUrl;
        }

        return ImageSelection.SelectDriver(null, openF1, knownImageUrl, remoteEnabled: true);
    }

    public async Task<ResolvedImage> ResolveTeamAsync(string teamId, int season)
    {
        var manifest = await GetManifestAsync();
        return ImageSelection.SelectTeam(manifest.FindConstructor(teamId, season));
    }

    private async Task<DriverStanding?> FindStandingAsync(int season, string driverId, CancellationToken cancellationToken)
    {
        try
        {
            var championship = await _catalog.GetDriversChampionshipAsync(season, cancellationToken);
            return championship.Value.Standings.FirstOrDefault(row =>
                string.Equals(row.DriverId, driverId, StringComparison.Ordinal));
        }
        catch (Exception)
        {
            return null;
        }
    }

    private async Task<MediaManifest> LoadManifestAsync()
    {
        try
        {
            using var response = await _http.GetAsync("images/manifest.json");
            if (!response.IsSuccessStatusCode)
            {
                return MediaManifest.Empty;
            }

            var json = await response.Content.ReadAsStringAsync();
            return MediaManifest.Parse(json);
        }
        catch (Exception)
        {
            return MediaManifest.Empty;
        }
    }
}
