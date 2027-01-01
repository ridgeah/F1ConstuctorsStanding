namespace F1Constructors.Core;

public static class ImageRules
{
    private static readonly HashSet<string> AllowedExtensions = new(StringComparer.OrdinalIgnoreCase)
    {
        ".webp", ".avif", ".png", ".jpg", ".svg"
    };

    public static bool IsAllowedRemoteUrl(string? url)
    {
        if (string.IsNullOrWhiteSpace(url) || IsPlaceholder(url))
        {
            return false;
        }

        if (!Uri.TryCreate(url, UriKind.Absolute, out var uri))
        {
            return false;
        }

        if (!string.Equals(uri.Scheme, Uri.UriSchemeHttps, StringComparison.OrdinalIgnoreCase))
        {
            return false;
        }

        return uri.Host.Equals("media.formula1.com", StringComparison.OrdinalIgnoreCase)
            || uri.Host.Equals("www.formula1.com", StringComparison.OrdinalIgnoreCase);
    }

    public static bool IsPlaceholder(string? url)
    {
        if (string.IsNullOrWhiteSpace(url))
        {
            return true;
        }

        if (!Uri.TryCreate(url, UriKind.Absolute, out var uri))
        {
            var trimmed = url.Trim();
            return StartsWithFallback(trimmed);
        }

        foreach (var segment in uri.AbsolutePath.Split('/', StringSplitOptions.RemoveEmptyEntries))
        {
            if (StartsWithFallback(segment))
            {
                return true;
            }
        }

        return false;
    }

    public static bool IsAllowedLocalSrc(string? src, string folder)
    {
        if (string.IsNullOrWhiteSpace(src))
        {
            return false;
        }

        var value = src.Trim().Replace('\\', '/');
        if (value.Contains("..", StringComparison.Ordinal)
            || value.StartsWith('/')
            || value.StartsWith("//", StringComparison.Ordinal)
            || value.Contains("://", StringComparison.Ordinal)
            || value.Contains(':', StringComparison.Ordinal))
        {
            return false;
        }

        var prefix = folder.Trim('/');
        if (!value.StartsWith(prefix + "/", StringComparison.Ordinal))
        {
            return false;
        }

        var extension = Path.GetExtension(value);
        return AllowedExtensions.Contains(extension);
    }

    public static string DriverInitials(string? name)
    {
        if (string.IsNullOrWhiteSpace(name))
        {
            return "?";
        }

        var parts = name.Split(' ', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        if (parts.Length == 0)
        {
            return "?";
        }

        if (parts.Length == 1)
        {
            return char.ToUpperInvariant(parts[0][0]).ToString();
        }

        return string.Concat(char.ToUpperInvariant(parts[0][0]), char.ToUpperInvariant(parts[^1][0]));
    }

    public static string TeamAbbreviation(string teamId, string? teamName)
    {
        return teamId switch
        {
            "mercedes" => "MER",
            "ferrari" => "FER",
            "red_bull" => "RBR",
            "mclaren" => "MCL",
            "rb" => "RB",
            "alpine" => "ALP",
            "haas" => "HAA",
            "audi" => "AUD",
            "williams" => "WIL",
            "aston_martin" => "AM",
            "cadillac" => "CAD",
            _ => DeriveAbbreviation(teamName)
        };
    }

    public static string NormaliseName(string? name)
    {
        if (string.IsNullOrWhiteSpace(name))
        {
            return string.Empty;
        }

        var folded = name.Trim().Normalize(System.Text.NormalizationForm.FormD);
        var chars = folded.Where(ch =>
            System.Globalization.CharUnicodeInfo.GetUnicodeCategory(ch) != System.Globalization.UnicodeCategory.NonSpacingMark
            && (char.IsLetterOrDigit(ch) || ch == ' ')).ToArray();
        return string.Join(' ', new string(chars).ToLowerInvariant().Split(' ', StringSplitOptions.RemoveEmptyEntries));
    }

    private static bool StartsWithFallback(string value) =>
        value.StartsWith("fallback.", StringComparison.OrdinalIgnoreCase);

    private static string DeriveAbbreviation(string? teamName)
    {
        if (string.IsNullOrWhiteSpace(teamName))
        {
            return "?";
        }

        var letters = new string(teamName.Where(char.IsLetterOrDigit).Take(3).ToArray()).ToUpperInvariant();
        return letters.Length == 0 ? "?" : letters;
    }
}
