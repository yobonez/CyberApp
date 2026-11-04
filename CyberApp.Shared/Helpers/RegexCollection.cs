using System.Text.RegularExpressions;

namespace CyberApp.Shared.Helpers;

public static partial class RegexCollection
{
    [GeneratedRegex(@"(?:[a-z0-9!#$%&'*+\x2f=?^_`\x7b-\x7d~\x2d]+(?:\.[a-z0-9!#$%&'*+\x2f=?^_`\x7b-\x7d~\x2d]+)*|""(?:[\x01-\x08\x0b\x0c\x0e-\x1f\x21\x23-\x5b\x5d-\x7f]|\\[\x01-\x09\x0b\x0c\x0e-\x7f])*"")@(?:(?:[a-z0-9](?:[a-z0-9\x2d]*[a-z0-9])?\.)+[a-z0-9](?:[a-z0-9\x2d]*[a-z0-9])?|\[(?:(?:(2(5[0-5]|[0-4][0-9])|1[0-9][0-9]|[1-9]?[0-9]))\.){3}(?:(2(5[0-5]|[0-4][0-9])|1[0-9][0-9]|[1-9]?[0-9])|[a-z0-9\x2d]*[a-z0-9]:(?:[\x01-\x08\x0b\x0c\x0e-\x1f\x21-\x5a\x53-\x7f]|\\[\x01-\x09\x0b\x0c\x0e-\x7f])+)\])",
        RegexOptions.IgnoreCase)]
    public static partial Regex EmailRegex();

    [GeneratedRegex(@"^((\+\d{1,3} )?\d{3} ?\d{3} ?\d{3}|(\+\d{1,3})?\d{9})$", RegexOptions.IgnoreCase)]
    public static partial Regex PhoneRegex();

    [GeneratedRegex(@"
    \A
    (?:
        # VeryStrong: 16+ characters and all four character categories
        (?<VeryStrong>
            (?=.{16,}\z)
            (?=.*\p{Ll})
            (?=.*\p{Lu})
            (?=.*\p{Nd})
            (?=.*[^\p{L}\p{N}\s])
            .+
        )

        |

        # Strong: 12+ characters and at least three categories
        (?<Strong>
            (?=.{12,}\z)
            (?:
                (?=.*\p{Ll})(?=.*\p{Lu})(?=.*\p{Nd})
              | (?=.*\p{Ll})(?=.*\p{Lu})(?=.*[^\p{L}\p{N}\s])
              | (?=.*\p{Ll})(?=.*\p{Nd})(?=.*[^\p{L}\p{N}\s])
              | (?=.*\p{Lu})(?=.*\p{Nd})(?=.*[^\p{L}\p{N}\s])
            )
            .+
        )

        |

        # Medium: 8+ characters and at least two categories
        (?<Medium>
            (?=.{8,}\z)
            (?:
                (?=.*\p{Ll})(?=.*\p{Lu})
              | (?=.*\p{Ll})(?=.*\p{Nd})
              | (?=.*\p{Ll})(?=.*[^\p{L}\p{N}\s])
              | (?=.*\p{Lu})(?=.*\p{Nd})
              | (?=.*\p{Lu})(?=.*[^\p{L}\p{N}\s])
              | (?=.*\p{Nd})(?=.*[^\p{L}\p{N}\s])
            )
            .+
        )

        |

        # Weak: any other nonempty password
        (?<Weak>.+)

        |

        # VeryWeak: empty password
        (?<VeryWeak>)
    )
    \z
    ",
        RegexOptions.IgnorePatternWhitespace | RegexOptions.Singleline)]
    public static partial Regex PasswordRegex();
}

