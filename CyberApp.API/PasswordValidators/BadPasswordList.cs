using System.Reflection;

namespace CyberApp.API.PasswordValidators;

/// <summary>
/// Blocklist of commonly used / expected passwords (NIST SP 800-63B-4: "compare against a list that contains
/// values known to be commonly used, expected, or compromised"). Loaded once from an embedded resource.
/// </summary>
public static class BadPasswordList
{
    private const string ResourceName = "CyberApp.API.Resources.bad-passwords.txt";
    private static readonly Lazy<HashSet<string>> Entries = new(Load);

    public static int Count => Entries.Value.Count;

    public static bool Contains(string candidate) => Entries.Value.Contains(candidate);

    /// <summary>
    /// True if the password - or an obvious disguise of it - is on the list: case changes, separators,
    /// leetspeak (p4ssw0rd), decoration with leading/trailing digits or symbols, or a short listed password
    /// simply repeated (passwordpassword).
    /// </summary>
    public static bool IsBad(string password)
    {
        foreach (var candidate in Variants(password))
        {
            if (candidate.Length > 0 && Contains(candidate))
                return true;
        }

        return false;
    }

    private static IEnumerable<string> Variants(string password)
    {
        var lower = password.ToLowerInvariant();
        // Symbols used as letters (p@ssw0rd, pa$$word, l!verpool) are decoded before separators are dropped.
        var symbolsDecoded = lower.Replace('@', 'a').Replace('$', 's').Replace('!', 'i').Replace('+', 't');
        var stripped = new string(lower.Where(char.IsLetterOrDigit).ToArray());
        var strippedDecoded = new string(symbolsDecoded.Where(char.IsLetterOrDigit).ToArray());

        var bases = new HashSet<string>
        {
            lower, stripped, strippedDecoded,
            Leet(strippedDecoded, 'i'), Leet(strippedDecoded, 'l')
        };

        foreach (var b in bases.ToArray())
        {
            bases.Add(b.Trim('0', '1', '2', '3', '4', '5', '6', '7', '8', '9'));
            bases.Add(new string(b.Where(char.IsLetter).ToArray()));
            var repeated = RepeatedUnit(b);
            if (repeated is not null)
                bases.Add(repeated);
        }

        foreach (var b in bases)
        {
            yield return b;
            var unit = RepeatedUnit(b);
            if (unit is not null)
                yield return unit;
        }
    }

    private static string Leet(string text, char oneAs) =>
        new(text.Select(c => c switch
        {
            '0' => 'o',
            '1' => oneAs,
            '3' => 'e',
            '4' => 'a',
            '5' => 's',
            '7' => 't',
            '8' => 'b',
            _ => c
        }).ToArray());

    /// <summary>"abcabcabc" -> "abc"; null when the text is not a repetition.</summary>
    private static string? RepeatedUnit(string text)
    {
        for (var length = 1; length <= text.Length / 2; length++)
        {
            if (text.Length % length != 0)
                continue;

            var unit = text[..length];
            var repeated = true;
            for (var i = length; i < text.Length; i += length)
            {
                if (string.CompareOrdinal(text, i, unit, 0, length) != 0)
                {
                    repeated = false;
                    break;
                }
            }

            if (repeated)
                return unit;
        }

        return null;
    }

    private static HashSet<string> Load()
    {
        using var stream = typeof(BadPasswordList).Assembly.GetManifestResourceStream(ResourceName)
            ?? throw new InvalidOperationException($"Embedded resource '{ResourceName}' was not found.");
        using var reader = new StreamReader(stream);

        var set = new HashSet<string>(StringComparer.Ordinal);
        while (reader.ReadLine() is { } line)
        {
            line = line.Trim();
            if (line.Length > 0 && line[0] != '#')
                set.Add(line.ToLowerInvariant());
        }

        return set;
    }
}
