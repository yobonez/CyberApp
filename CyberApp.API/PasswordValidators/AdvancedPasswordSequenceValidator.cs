using CyberApp.ApplicationService.Interfaces.Service;
using CyberApp.Domain.Entities.Identity;
using Microsoft.AspNetCore.Identity;

namespace CyberApp.API.PasswordValidators;

/// <summary>
/// Variant 3 password rule: no keyboard sequences (qwerty, asdf) and no ascending runs (1234, abcd).
/// An API administrator switches it on or off at runtime (<c>SecuritySettings.SequenceValidatorEnabled</c>);
/// it is no longer a static option only the systems administrator can change.
/// </summary>
public class AdvancedSequencePasswordValidator(ISecuritySettingsService settings) : IPasswordValidator<ApplicationUser>
{
    private const int MaxAllowedSequenceLength = 3; 

    private static readonly string[] QwertyRows =
    {
        "`1234567890-=",
        "qwertyuiop[]\\",
        "asdfghjkl;'",
        "zxcvbnm,./"
    };

    private static readonly string[] ShiftedQwertyRows =
    {
        "~!@#$%^&*()_+",
        "QWERTYUIOP{}|",
        "ASDFGHJKL:\"",
        "ZXCVBNM<>?"
    };

    private static readonly string[] NumpadRows =
    {
        "789",
        "456",
        "123",
        "0"
    };

    public async Task<IdentityResult> ValidateAsync(
        UserManager<ApplicationUser> manager,
        ApplicationUser user,
        string? password)
    {
        if (string.IsNullOrEmpty(password))
            return IdentityResult.Success;

        var current = await settings.GetAsync();
        if (!current.SequenceValidatorEnabled)
            return IdentityResult.Success;

        if (HasAlphabeticalOrNumericRun(password) ||
            HasRepeatedCharacters(password) ||
            HasKeyboardWalk(password, QwertyRows) ||
            HasKeyboardWalk(password, ShiftedQwertyRows) ||
            HasKeyboardWalk(password, NumpadRows))
        {
            return IdentityResult.Failed(new IdentityError
            {
                Code = "PasswordWeakSequence",
                Description = "The password must not contain keyboard sequences (qwerty, asdf), ascending/descending runs (1234, abcd) or repeated characters (aaaa)."
            });
        }

        return IdentityResult.Success;
    }

    /// <summary>
    /// Detects ascending or descending ASCII runs (e.g., "abcd", "dcba", "1234", "9876")
    /// </summary>
    private static bool HasAlphabeticalOrNumericRun(string password)
    {
        var lower = password.ToLowerInvariant();
        int ascCount = 1;
        int descCount = 1;

        for (int i = 1; i < lower.Length; i++)
        {
            // Only evaluate letters and digits so symbols don't trigger false ASCII table runs
            if (!char.IsLetterOrDigit(lower[i]) || !char.IsLetterOrDigit(lower[i - 1]))
            {
                ascCount = 1;
                descCount = 1;
                continue;
            }

            int diff = lower[i] - lower[i - 1];

            ascCount = (diff == 1) ? ascCount + 1 : 1;
            descCount = (diff == -1) ? descCount + 1 : 1;

            if (ascCount > MaxAllowedSequenceLength || descCount > MaxAllowedSequenceLength)
                return true;
        }

        return false;
    }

    /// <summary>
    /// Detects repeated identical characters (e.g., "aaaa", "1111")
    /// </summary>
    private static bool HasRepeatedCharacters(string password)
    {
        int repeatCount = 1;
        for (int i = 1; i < password.Length; i++)
        {
            repeatCount = (password[i] == password[i - 1]) ? repeatCount + 1 : 1;
            if (repeatCount > MaxAllowedSequenceLength)
                return true;
        }
        return false;
    }

    /// <summary>
    /// Detects 2D spatial walks on a keyboard grid (horizontal, vertical, diagonal, and reverse)
    /// </summary>
    private static bool HasKeyboardWalk(string password, string[] layout)
    {
        // Map every character in the layout to its (row, col) coordinate
        var coords = new Dictionary<char, (int Row, int Col)>();
        for (int r = 0; r < layout.Length; r++)
        {
            for (int c = 0; c < layout[r].Length; c++)
            {
                coords[layout[r][c]] = (r, c);
            }
        }

        // Normalize case if the layout is lowercase
        string input = char.IsLower(layout[1][0]) ? password.ToLowerInvariant() : password;

        int walkLength = 1;
        (int dRow, int dCol)? currentDirection = null;

        for (int i = 1; i < input.Length; i++)
        {
            if (!coords.TryGetValue(input[i - 1], out var prev) ||
                !coords.TryGetValue(input[i], out var curr))
            {
                walkLength = 1;
                currentDirection = null;
                continue;
            }

            int dRow = curr.Row - prev.Row;
            int dCol = curr.Col - prev.Col;

            // Adjacent keys on a grid have row/col delta of -1, 0, or 1 (excluding staying on the same key)
            bool isAdjacent = Math.Abs(dRow) <= 1 && Math.Abs(dCol) <= 1 && (dRow != 0 || dCol != 0);

            if (isAdjacent)
            {
                // Check if continuing in the exact same straight-line direction (e.g., 1->q->a->z)
                if (currentDirection == (dRow, dCol))
                {
                    walkLength++;
                }
                else
                {
                    currentDirection = (dRow, dCol);
                    walkLength = 2;
                }

                if (walkLength > MaxAllowedSequenceLength)
                    return true;
            }
            else
            {
                walkLength = 1;
                currentDirection = null;
            }
        }

        return false;
    }
}