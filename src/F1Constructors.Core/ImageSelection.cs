namespace F1Constructors.Core;

public enum ImageSourceKind
{
    Local,
    OpenF1,
    F1Api,
    Fallback
}

public sealed record ResolvedImage(string? Src, ImageSourceKind Kind, string? Background = null, bool Remote = false);

public static class ImageSelection
{
    public static ResolvedImage SelectDriver(
        ManifestAsset? local,
        string? openF1Url,
        string? f1ApiUrl,
        bool remoteEnabled)
    {
        if (local?.Src is not null)
        {
            return new ResolvedImage(local.Src, ImageSourceKind.Local, local.Background);
        }

        if (remoteEnabled && ImageRules.IsAllowedRemoteUrl(openF1Url))
        {
            return new ResolvedImage(openF1Url, ImageSourceKind.OpenF1, Remote: true);
        }

        if (remoteEnabled && ImageRules.IsAllowedRemoteUrl(f1ApiUrl))
        {
            return new ResolvedImage(f1ApiUrl, ImageSourceKind.F1Api, Remote: true);
        }

        return new ResolvedImage(null, ImageSourceKind.Fallback);
    }

    public static ResolvedImage SelectTeam(ManifestAsset? local)
    {
        if (local?.Src is not null)
        {
            return new ResolvedImage(local.Src, ImageSourceKind.Local, local.Background ?? "light");
        }

        return new ResolvedImage(null, ImageSourceKind.Fallback, "dark");
    }
}
