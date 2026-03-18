using System.Text;
using System.Text.RegularExpressions;

namespace JobSearch.Api.Extensions;

/// <summary>
/// Provides methods for sanitizing strings to ensure database compatibility.
/// </summary>
public static partial class StringSanitizer
{
    /// <summary>
    /// Sanitizes a string by removing or replacing problematic Unicode characters
    /// that can cause encoding issues with PostgreSQL/Npgsql.
    /// This includes surrogate pairs (like Mathematical Alphanumeric Symbols used for
    /// fancy text on social media: 𝐀𝐁𝐂, 𝕒𝕓𝕔, etc.)
    /// </summary>
    public static string? SanitizeForDatabase(this string? text)
    {
        if (string.IsNullOrEmpty(text))
            return text;

        var sb = new StringBuilder(text.Length);

        for (var i = 0; i < text.Length; i++)
        {
            var c = text[i];

            // Check for surrogate pairs (characters outside BMP like emoji and fancy text)
            if (char.IsHighSurrogate(c))
            {
                if (i + 1 < text.Length && char.IsLowSurrogate(text[i + 1]))
                {
                    // Get the full Unicode code point
                    var codePoint = char.ConvertToUtf32(c, text[i + 1]);

                    // Mathematical Alphanumeric Symbols (U+1D400 to U+1D7FF)
                    // These are fancy letters like 𝐀𝐁𝐂, 𝕒𝕓𝕔, 𝒜ℬ𝒞, etc.
                    if (codePoint >= 0x1D400 && codePoint <= 0x1D7FF)
                    {
                        // Try to convert to regular ASCII equivalent
                        var normalized = NormalizeMathematicalAlphanumeric(codePoint);
                        if (normalized.HasValue)
                        {
                            sb.Append(normalized.Value);
                            i++; // Skip the low surrogate
                            continue;
                        }
                    }

                    // Common emoji ranges - replace with placeholder or skip
                    if (codePoint >= 0x1F300 && codePoint <= 0x1F9FF)
                    {
                        // Skip emoji
                        i++;
                        continue;
                    }

                    // Other surrogate pairs - try to keep if safe, otherwise skip
                    // For safety, skip all other surrogate pairs that might cause issues
                    i++;
                    continue;
                }
                else
                {
                    // Orphaned high surrogate - skip it
                    continue;
                }
            }
            else if (char.IsLowSurrogate(c))
            {
                // Orphaned low surrogate - skip it
                continue;
            }
            else
            {
                // Regular BMP character - keep it
                sb.Append(c);
            }
        }

        return sb.ToString();
    }

    /// <summary>
    /// Converts Mathematical Alphanumeric Symbols to their ASCII equivalents.
    /// </summary>
    private static char? NormalizeMathematicalAlphanumeric(int codePoint)
    {
        // Mathematical Bold (U+1D400-U+1D433)
        if (codePoint >= 0x1D400 && codePoint <= 0x1D419)
            return (char)('A' + (codePoint - 0x1D400));
        if (codePoint >= 0x1D41A && codePoint <= 0x1D433)
            return (char)('a' + (codePoint - 0x1D41A));

        // Mathematical Italic (U+1D434-U+1D467)
        if (codePoint >= 0x1D434 && codePoint <= 0x1D44D)
            return (char)('A' + (codePoint - 0x1D434));
        if (codePoint >= 0x1D44E && codePoint <= 0x1D467)
            return (char)('a' + (codePoint - 0x1D44E));

        // Mathematical Bold Italic (U+1D468-U+1D49B)
        if (codePoint >= 0x1D468 && codePoint <= 0x1D481)
            return (char)('A' + (codePoint - 0x1D468));
        if (codePoint >= 0x1D482 && codePoint <= 0x1D49B)
            return (char)('a' + (codePoint - 0x1D482));

        // Mathematical Script (U+1D49C-U+1D4CF)
        if (codePoint >= 0x1D49C && codePoint <= 0x1D4B5)
            return (char)('A' + (codePoint - 0x1D49C));
        if (codePoint >= 0x1D4B6 && codePoint <= 0x1D4CF)
            return (char)('a' + (codePoint - 0x1D4B6));

        // Mathematical Bold Script (U+1D4D0-U+1D503)
        if (codePoint >= 0x1D4D0 && codePoint <= 0x1D4E9)
            return (char)('A' + (codePoint - 0x1D4D0));
        if (codePoint >= 0x1D4EA && codePoint <= 0x1D503)
            return (char)('a' + (codePoint - 0x1D4EA));

        // Mathematical Fraktur (U+1D504-U+1D537)
        if (codePoint >= 0x1D504 && codePoint <= 0x1D51D)
            return (char)('A' + (codePoint - 0x1D504));
        if (codePoint >= 0x1D51E && codePoint <= 0x1D537)
            return (char)('a' + (codePoint - 0x1D51E));

        // Mathematical Double-Struck (U+1D538-U+1D56B) - "Outline" letters like 𝕒𝕓𝕔
        if (codePoint >= 0x1D538 && codePoint <= 0x1D551)
            return (char)('A' + (codePoint - 0x1D538));
        if (codePoint >= 0x1D552 && codePoint <= 0x1D56B)
            return (char)('a' + (codePoint - 0x1D552));

        // Mathematical Bold Fraktur (U+1D56C-U+1D59F)
        if (codePoint >= 0x1D56C && codePoint <= 0x1D585)
            return (char)('A' + (codePoint - 0x1D56C));
        if (codePoint >= 0x1D586 && codePoint <= 0x1D59F)
            return (char)('a' + (codePoint - 0x1D586));

        // Mathematical Sans-Serif (U+1D5A0-U+1D5D3)
        if (codePoint >= 0x1D5A0 && codePoint <= 0x1D5B9)
            return (char)('A' + (codePoint - 0x1D5A0));
        if (codePoint >= 0x1D5BA && codePoint <= 0x1D5D3)
            return (char)('a' + (codePoint - 0x1D5BA));

        // Mathematical Sans-Serif Bold (U+1D5D4-U+1D607)
        if (codePoint >= 0x1D5D4 && codePoint <= 0x1D5ED)
            return (char)('A' + (codePoint - 0x1D5D4));
        if (codePoint >= 0x1D5EE && codePoint <= 0x1D607)
            return (char)('a' + (codePoint - 0x1D5EE));

        // Mathematical Sans-Serif Italic (U+1D608-U+1D63B)
        if (codePoint >= 0x1D608 && codePoint <= 0x1D621)
            return (char)('A' + (codePoint - 0x1D608));
        if (codePoint >= 0x1D622 && codePoint <= 0x1D63B)
            return (char)('a' + (codePoint - 0x1D622));

        // Mathematical Sans-Serif Bold Italic (U+1D63C-U+1D66F)
        if (codePoint >= 0x1D63C && codePoint <= 0x1D655)
            return (char)('A' + (codePoint - 0x1D63C));
        if (codePoint >= 0x1D656 && codePoint <= 0x1D66F)
            return (char)('a' + (codePoint - 0x1D656));

        // Mathematical Monospace (U+1D670-U+1D6A3)
        if (codePoint >= 0x1D670 && codePoint <= 0x1D689)
            return (char)('A' + (codePoint - 0x1D670));
        if (codePoint >= 0x1D68A && codePoint <= 0x1D6A3)
            return (char)('a' + (codePoint - 0x1D68A));

        // Mathematical Bold Digits (U+1D7CE-U+1D7D7)
        if (codePoint >= 0x1D7CE && codePoint <= 0x1D7D7)
            return (char)('0' + (codePoint - 0x1D7CE));

        // Mathematical Double-Struck Digits (U+1D7D8-U+1D7E1)
        if (codePoint >= 0x1D7D8 && codePoint <= 0x1D7E1)
            return (char)('0' + (codePoint - 0x1D7D8));

        // Mathematical Sans-Serif Digits (U+1D7E2-U+1D7EB)
        if (codePoint >= 0x1D7E2 && codePoint <= 0x1D7EB)
            return (char)('0' + (codePoint - 0x1D7E2));

        // Mathematical Sans-Serif Bold Digits (U+1D7EC-U+1D7F5)
        if (codePoint >= 0x1D7EC && codePoint <= 0x1D7F5)
            return (char)('0' + (codePoint - 0x1D7EC));

        // Mathematical Monospace Digits (U+1D7F6-U+1D7FF)
        if (codePoint >= 0x1D7F6 && codePoint <= 0x1D7FF)
            return (char)('0' + (codePoint - 0x1D7F6));

        return null;
    }

    /// <summary>
    /// Sanitizes a string for use in AI prompts by removing characters that can break JSON serialization.
    /// This includes database sanitization plus additional control character removal.
    /// </summary>
    public static string? SanitizeForAi(this string? text)
    {
        if (string.IsNullOrEmpty(text))
            return text;

        // First apply database sanitization (removes emojis, fancy unicode, etc.)
        var sanitized = text.SanitizeForDatabase();

        if (string.IsNullOrEmpty(sanitized))
            return sanitized;

        var sb = new StringBuilder(sanitized.Length);

        foreach (var c in sanitized)
        {
            // Skip control characters except newlines and tabs
            if (char.IsControl(c) && c != '\n' && c != '\r' && c != '\t')
                continue;

            // Replace characters that can break JSON
            switch (c)
            {
                case '\u0000': // Null character
                case '\u001F': // Unit separator
                case '\u007F': // DEL character
                    continue;
                default:
                    sb.Append(c);
                    break;
            }
        }

        return sb.ToString();
    }
}
