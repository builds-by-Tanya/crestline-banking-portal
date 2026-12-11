using System.Text.RegularExpressions;

namespace Crestline.Core.Validation;

public static partial class IndianContactValidator
{
    public const string MobileErrorMessage =
        "Enter a valid 10-digit Indian mobile number (e.g., +91 98765 43210).";

    public const string PinCodeErrorMessage =
        "Enter a valid 6-digit Indian PIN code (e.g., 110001).";

    [GeneratedRegex(@"^(?:\+?91)?([6-9][0-9]{9})$")]
    private static partial Regex IndianMobilePattern();

    [GeneratedRegex(@"^[1-9][0-9]{5}$")]
    private static partial Regex IndianPinCodePattern();

    public static bool TryNormalizeMobile(string? input, out string normalized)
    {
        normalized = string.Empty;
        if (string.IsNullOrWhiteSpace(input))
            return false;

        var compact = input.Trim()
            .Replace(" ", string.Empty, StringComparison.Ordinal)
            .Replace("-", string.Empty, StringComparison.Ordinal);

        var match = IndianMobilePattern().Match(compact);
        if (!match.Success)
            return false;

        normalized = $"+91{match.Groups[1].Value}";
        return true;
    }

    public static bool TryNormalizePinCode(string? input, out string normalized)
    {
        normalized = string.Empty;
        if (string.IsNullOrWhiteSpace(input))
            return false;

        var trimmed = input.Trim();
        if (!IndianPinCodePattern().IsMatch(trimmed))
            return false;

        normalized = trimmed;
        return true;
    }
}
