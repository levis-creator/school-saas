using System.Text.RegularExpressions;

namespace Soma.Common.Utils;

public static partial class KenyanPhone
{
    [GeneratedRegex(@"[^\d+]")]
    private static partial Regex NonDigitPattern();

    public static string? Normalize(string? raw)
    {
        if (string.IsNullOrWhiteSpace(raw))
        {
            return null;
        }

        var cleaned = NonDigitPattern().Replace(raw, string.Empty);

        if (cleaned.StartsWith("+254"))
        {
            cleaned = cleaned[1..];
        }
        else if (cleaned.StartsWith("254"))
        {
            // already E.164 without plus
        }
        else if (cleaned.StartsWith('0'))
        {
            cleaned = "254" + cleaned[1..];
        }
        else if (cleaned.StartsWith('7') || cleaned.StartsWith('1'))
        {
            cleaned = "254" + cleaned;
        }

        return cleaned.Length == 12 && cleaned.StartsWith("254") ? cleaned : null;
    }
}
