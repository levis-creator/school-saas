using System.Text.RegularExpressions;

namespace Soma.Common.Utils;

public static partial class Sanitiser
{
    [GeneratedRegex(@"\b\d{6,}\b")]
    private static partial Regex LongDigitRun();

    [GeneratedRegex(@"[A-Za-z0-9._%+\-]+@[A-Za-z0-9.\-]+\.[A-Za-z]{2,}")]
    private static partial Regex EmailPattern();

    private static readonly string[] PiiHints =
    [
        "Email", "Phone", "NationalId", "Passport", "IdNumber", "Address",
    ];

    public static string Sanitise(string? value)
    {
        if (string.IsNullOrEmpty(value))
        {
            return string.Empty;
        }

        var s = EmailPattern().Replace(value, "***@***");
        s = LongDigitRun().Replace(s, "***");
        return s;
    }

    public static bool IsLikelyPii(string propertyName) =>
        PiiHints.Any(hint => propertyName.Contains(hint, StringComparison.OrdinalIgnoreCase));

    public static string Mask(string value)
    {
        if (string.IsNullOrEmpty(value))
        {
            return string.Empty;
        }
        if (value.Length <= 4)
        {
            return new string('*', value.Length);
        }
        return value[..2] + new string('*', value.Length - 4) + value[^2..];
    }
}
