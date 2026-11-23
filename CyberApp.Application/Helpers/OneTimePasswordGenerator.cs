using System.Security.Cryptography;

namespace CyberApp.ApplicationService.Helpers;

/// <summary>
/// Variant 3 one-time password: a phrase of 4 random words from a list, joined by dashes
/// (e.g. "koń-rower-zima-lampa"). The format is fixed; validity (24 h) is enforced elsewhere.
/// </summary>
public static class OneTimePasswordGenerator
{
    private static readonly string[] Words = { "koń", "rower", "zima", "lampa", "drzewo", "chmura", "rzeka", "zegar", "okno", "książka" };

    public static string GenerateFourWordPassphrase()
    {
        var selected = Enumerable.Range(0, 4)
            .Select(_ => Words[RandomNumberGenerator.GetInt32(Words.Length)]);
        return string.Join("-", selected);
    }
}
