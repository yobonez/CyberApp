using System.Security.Cryptography;

namespace CyberApp.ApplicationService.Helpers;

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