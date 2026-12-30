using System.Text.RegularExpressions;

namespace ChaniLashes.Application.Common.Validation;

public static partial class SerbianPhoneRules
{
    /// <summary>
    /// Strips spaces, dashes, slashes, and parentheses and normalizes
    /// valid Serbian mobile numbers (06... or 003816... or +3816...) to +3816... format.
    /// </summary>
    public static string Normalize(string? rawPhone)
    {
        if (string.IsNullOrWhiteSpace(rawPhone))
            return string.Empty;

        var cleaned = CleanupRegex().Replace(rawPhone.Trim(), string.Empty);

        if (cleaned.StartsWith("00381", StringComparison.Ordinal))
            return "+381" + cleaned[5..];

        if (cleaned.StartsWith("06", StringComparison.Ordinal))
            return "+381" + cleaned[1..];

        if (cleaned.StartsWith("381", StringComparison.Ordinal) && !cleaned.StartsWith('+'))
            return "+" + cleaned;

        return cleaned;
    }

    public static bool IsValid(string? rawPhone)
    {
        var normalized = Normalize(rawPhone);
        return SerbianMobileRegex().IsMatch(normalized);
    }

    [GeneratedRegex(@"[\s\-/\(\)]+")]
    private static partial Regex CleanupRegex();

    // Serbian mobile numbers: +3816[0-9] followed by 6 to 8 digits
    [GeneratedRegex(@"^\+3816[0-9]{7,9}$")]
    private static partial Regex SerbianMobileRegex();
}
