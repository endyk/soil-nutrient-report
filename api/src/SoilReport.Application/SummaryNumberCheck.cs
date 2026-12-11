using System.Globalization;
using System.Text.Json;
using System.Text.RegularExpressions;

namespace SoilReport.Application;

/// <summary>
/// Guards the AI summary: every number the text states must also appear in the report, with the same value after
/// formatting is normalised ($4,800 equals 4800.00). Only JSON numbers and the parts of dates count; a number typed inside
/// a string (a field name, a note) never makes a figure valid. The model explains; it never introduces a figure of its own.
/// A rounded figure the report does not show (6,500 for 6470.00) is a different number and is rejected.
/// </summary>
public static partial class SummaryNumberCheck
{
    // A number is not glued to a letter or digit before it, so P2O5 and K2O are chemical names, not figures.
    // Thousands groups need a comma (1,904); "1904" is read as plain digits. A trailing "." or "," is prose, not part of it.
    [GeneratedRegex(@"(?<![\p{L}\d])(?:\d{1,3}(?:,\d{3})+|\d+)(?:\.\d+)?")]
    private static partial Regex NumberPattern();

    [GeneratedRegex(@"^(\d{4})-(\d{2})-(\d{2})$")]
    private static partial Regex DatePattern();

    /// <summary>The numbers in <paramref name="summary"/> that <paramref name="reportJson"/> does not contain, as written, once each.</summary>
    public static IReadOnlyList<string> FindUnsupportedNumbers(string summary, string reportJson)
    {
        using var report = JsonDocument.Parse(reportJson);
        var supported = new HashSet<decimal>();
        CollectNumbers(report.RootElement, supported);

        var unsupported = new List<string>();
        var seen = new HashSet<decimal>();
        foreach (Match match in NumberPattern().Matches(summary))
        {
            var value = Parse(match.Value);
            if (!supported.Contains(value) && seen.Add(value)) unsupported.Add(match.Value);
        }
        return unsupported;
    }

    private static void CollectNumbers(JsonElement element, HashSet<decimal> into)
    {
        switch (element.ValueKind)
        {
            case JsonValueKind.Number:
                into.Add(element.GetDecimal());
                break;
            case JsonValueKind.String:
                // Strings are user-typed or free text (field name, region, notes): a number inside one is not a computed figure.
                // The one exception is a date, whose year, month and day the report computes with.
                if (DatePattern().Match(element.GetString()!) is { Success: true } date)
                    foreach (Group part in date.Groups.Values.Skip(1)) into.Add(Parse(part.Value));
                break;
            case JsonValueKind.Array:
                foreach (var item in element.EnumerateArray()) CollectNumbers(item, into);
                break;
            case JsonValueKind.Object:
                foreach (var property in element.EnumerateObject()) CollectNumbers(property.Value, into);
                break;
        }
    }

    private static decimal Parse(string written) =>
        decimal.Parse(written.Replace(",", ""), NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture);
}
