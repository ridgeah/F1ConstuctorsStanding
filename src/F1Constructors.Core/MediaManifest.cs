using System.Text.Json;
using System.Text.Json.Serialization;

namespace F1Constructors.Core;

public sealed class MediaManifest
{
    public int Version { get; init; } = 1;

    public bool RemoteDriverImages { get; init; } = true;

    public IReadOnlyDictionary<string, ManifestAsset?> Drivers { get; init; } =
        new Dictionary<string, ManifestAsset?>(StringComparer.Ordinal);

    public IReadOnlyDictionary<string, ManifestAsset?> Constructors { get; init; } =
        new Dictionary<string, ManifestAsset?>(StringComparer.Ordinal);

    public static MediaManifest Empty { get; } = new() { RemoteDriverImages = false };

    public static MediaManifest Parse(string? json)
    {
        if (string.IsNullOrWhiteSpace(json))
        {
            return Empty;
        }

        var trimmed = json.TrimStart();
        if (trimmed.StartsWith('<'))
        {
            return Empty;
        }

        try
        {
            var dto = JsonSerializer.Deserialize<ManifestDto>(json, JsonOptions);
            if (dto is null)
            {
                return Empty;
            }

            return new MediaManifest
            {
                Version = dto.Version ?? 1,
                RemoteDriverImages = dto.RemoteDriverImages ?? true,
                Drivers = MapAssets(dto.Drivers, "images/drivers"),
                Constructors = MapAssets(dto.Constructors, "images/teams")
            };
        }
        catch (JsonException)
        {
            return Empty;
        }
    }

    public ManifestAsset? FindDriver(string driverId, int season) =>
        Find(Drivers, driverId, season, "images/drivers");

    public ManifestAsset? FindConstructor(string teamId, int season) =>
        Find(Constructors, teamId, season, "images/teams");

    public IReadOnlyList<ManifestCredit> Credits()
    {
        var credits = new List<ManifestCredit>();
        Collect(Drivers, credits);
        Collect(Constructors, credits);
        return credits
            .DistinctBy(item => (item.Credit, item.SourceUrl, item.Licence))
            .ToList();
    }

    private static ManifestAsset? Find(
        IReadOnlyDictionary<string, ManifestAsset?> source,
        string id,
        int season,
        string folder)
    {
        if (!source.TryGetValue(id, out var asset) || asset is null)
        {
            return null;
        }

        if (asset.Seasons is not null
            && asset.Seasons.TryGetValue(season.ToString(), out var seasonal)
            && seasonal is not null
            && ImageRules.IsAllowedLocalSrc(seasonal.Src, folder))
        {
            return seasonal;
        }

        return ImageRules.IsAllowedLocalSrc(asset.Src, folder) ? asset : null;
    }

    private static Dictionary<string, ManifestAsset?> MapAssets(
        Dictionary<string, ManifestAssetDto?>? source,
        string folder)
    {
        var mapped = new Dictionary<string, ManifestAsset?>(StringComparer.Ordinal);
        if (source is null)
        {
            return mapped;
        }

        foreach (var (key, value) in source)
        {
            mapped[key] = value is null ? null : MapAsset(value, folder);
        }

        return mapped;
    }

    private static ManifestAsset? MapAsset(ManifestAssetDto dto, string folder)
    {
        Dictionary<string, ManifestAsset?>? seasons = null;
        if (dto.Seasons is not null)
        {
            seasons = new Dictionary<string, ManifestAsset?>(StringComparer.Ordinal);
            foreach (var (year, seasonal) in dto.Seasons)
            {
                seasons[year] = seasonal is null ? null : MapAsset(seasonal, folder);
            }
        }

        var src = dto.Src;
        if (!string.IsNullOrWhiteSpace(src) && !ImageRules.IsAllowedLocalSrc(src, folder))
        {
            src = null;
        }

        if (src is null && (seasons is null || seasons.Count == 0))
        {
            return seasons is null ? null : new ManifestAsset(null, dto.Credit, dto.SourceUrl, dto.Licence, dto.Background, seasons);
        }

        return new ManifestAsset(src, dto.Credit, dto.SourceUrl, dto.Licence, NormaliseBackground(dto.Background), seasons);
    }

    private static string? NormaliseBackground(string? background) =>
        background is "light" or "dark" ? background : null;

    private static void Collect(IReadOnlyDictionary<string, ManifestAsset?> source, List<ManifestCredit> credits)
    {
        foreach (var asset in source.Values)
        {
            AddCredit(asset, credits);
            if (asset?.Seasons is null)
            {
                continue;
            }

            foreach (var seasonal in asset.Seasons.Values)
            {
                AddCredit(seasonal, credits);
            }
        }
    }

    private static void AddCredit(ManifestAsset? asset, List<ManifestCredit> credits)
    {
        if (asset is null || string.IsNullOrWhiteSpace(asset.Src) || string.IsNullOrWhiteSpace(asset.Credit))
        {
            return;
        }

        credits.Add(new ManifestCredit(asset.Credit, asset.SourceUrl, asset.Licence));
    }

    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNameCaseInsensitive = true
    };

    private sealed class ManifestDto
    {
        public int? Version { get; set; }
        public bool? RemoteDriverImages { get; set; }
        public Dictionary<string, ManifestAssetDto?>? Drivers { get; set; }
        public Dictionary<string, ManifestAssetDto?>? Constructors { get; set; }
    }

    private sealed class ManifestAssetDto
    {
        public string? Src { get; set; }
        public string? Credit { get; set; }
        public string? SourceUrl { get; set; }
        public string? Licence { get; set; }
        public string? Background { get; set; }
        public Dictionary<string, ManifestAssetDto?>? Seasons { get; set; }
    }
}

public sealed record ManifestAsset(
    string? Src,
    string? Credit,
    string? SourceUrl,
    string? Licence,
    string? Background,
    IReadOnlyDictionary<string, ManifestAsset?>? Seasons);

public sealed record ManifestCredit(string Credit, string? SourceUrl, string? Licence);
