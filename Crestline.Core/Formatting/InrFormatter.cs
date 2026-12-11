using System.Globalization;

namespace Crestline.Core.Formatting;

public static class InrFormatter
{
    private static readonly CultureInfo EnInCulture = CultureInfo.GetCultureInfo("en-IN");

    public static string Format(decimal amount, bool includeDecimals = false)
    {
        var pattern = includeDecimals ? "N2" : "N0";
        return $"₹{amount.ToString(pattern, EnInCulture)}";
    }
}
