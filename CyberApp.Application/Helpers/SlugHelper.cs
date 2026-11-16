using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;

namespace CyberApp.ApplicationService.Helpers;

public static partial class SlugHelper
{
    public static string GenerateSlug(string phrase)
    {
        if (string.IsNullOrWhiteSpace(phrase))
            return Guid.NewGuid().ToString("N")[..8];

        // 1. Normalize and strip diacritics (e.g., "Łódź" -> "Lodz")
        var normalized = phrase.Normalize(NormalizationForm.FormD);
        var sb = new StringBuilder();
        foreach (var c in normalized)
        {
            if (CharUnicodeInfo.GetUnicodeCategory(c) != UnicodeCategory.NonSpacingMark)
                sb.Append(c == 'ł' ? 'l' : c == 'Ł' ? 'L' : c);
        }

        var str = sb.ToString().Normalize(NormalizationForm.FormC).ToLowerInvariant();

        // 2. Remove invalid characters, collapse spaces/hyphens
        str = InvalidCharsRegex().Replace(str, "");
        str = WhitespaceRegex().Replace(str, "-").Trim('-');

        return string.IsNullOrEmpty(str) ? Guid.NewGuid().ToString("N")[..8] : str;
    }

    [GeneratedRegex(@"[^a-z0-9\s-]")]
    private static partial Regex InvalidCharsRegex();

    [GeneratedRegex(@"[\s-]+")]
    private static partial Regex WhitespaceRegex();
}