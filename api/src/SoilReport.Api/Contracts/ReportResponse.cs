using SoilReport.Application;
using SoilReport.Domain;

namespace SoilReport.Api.Contracts;

public sealed record NutrientLineResponse(
    string Nutrient,
    string Name,
    decimal CurrentPoundsPerAcre,
    decimal AdjustmentPoundsPerAcre,
    decimal PoundsPerAcreAtAcquisition,
    decimal BaselinePoundsPerAcre,
    decimal ExcessPoundsPerAcre,
    decimal ExcessTotalPounds,
    decimal PricePerPound,
    DateOnly PriceEffectiveDate,
    decimal Value,
    string? Note);

public sealed record AmortizationEntryResponse(int Year, decimal Amount, decimal Remaining);

public sealed record AmortizationResponse(int Years, IReadOnlyList<AmortizationEntryResponse> Schedule);

public sealed record ReportResponse(
    string FieldName,
    string Region,
    decimal Acres,
    DateOnly AcquisitionDate,
    DateOnly SampledOn,
    bool HistoryMissing,
    IReadOnlyList<NutrientLineResponse> Lines,
    decimal TotalValue,
    IReadOnlyList<string> Warnings,
    AmortizationResponse Amortization,
    string Disclaimer)
{
    public const string DisclaimerText = "Illustrative calculation with synthetic data. Not agronomic, financial or tax advice.";
    public const string HistoryMissingWarning = "history missing: estimate assumes no change";

    /// <summary>Rounding happens here, at the edge, and nowhere else: money to cents, pounds to 4 places.</summary>
    public static ReportResponse From(NutrientReport report)
    {
        var total = Cents(report.TotalValue);
        return new ReportResponse(
            report.FieldName,
            report.Region,
            Plain(report.Acres),
            report.AcquisitionDate,
            report.SampledOn,
            report.HistoryMissing,
            report.Lines.Select(l => new NutrientLineResponse(
                l.Nutrient, l.Name, Pounds(l.CurrentPoundsPerAcre), Pounds(l.AdjustmentPoundsPerAcre), Pounds(l.PoundsPerAcreAtAcquisition),
                Pounds(l.BaselinePoundsPerAcre), Pounds(l.ExcessPoundsPerAcre), Pounds(l.ExcessTotalPounds), Plain(l.PricePerPound),
                l.PriceEffectiveDate, Cents(l.Value), l.Note)).ToList(),
            total,
            report.HistoryMissing ? [HistoryMissingWarning] : [],
            new AmortizationResponse(report.AmortizationYears, Schedule(report, total)),
            DisclaimerText);
    }

    /// <summary>Whole cents per year; the last year absorbs the rounding remainder so the schedule sums to the total.</summary>
    private static List<AmortizationEntryResponse> Schedule(NutrientReport report, decimal total)
    {
        var years = report.AmortizationYears;
        var annual = Cents(total / years);
        var entries = new List<AmortizationEntryResponse>(years);
        var remaining = total;
        for (var year = 1; year <= years; year++)
        {
            var amount = year == years ? remaining : annual;
            remaining -= amount;
            entries.Add(new AmortizationEntryResponse(year, amount, remaining));
        }
        return entries;
    }

    public static decimal Cents(decimal value) => Plain(Math.Round(value, 2, MidpointRounding.AwayFromZero));
    private static decimal Pounds(decimal value) => Plain(Math.Round(value, 4, MidpointRounding.AwayFromZero));

    /// <summary>Drops trailing zeros so a value computed in memory and the same value read back from SQL serialize identically.</summary>
    public static decimal Plain(decimal value) => value / 1.0000000000000000000000000000m;
}

public sealed record SavedReportResponse(Guid Id, DateTimeOffset CreatedAt, ReportResponse Report)
{
    public static SavedReportResponse From(SavedReport saved) => new(saved.Id, saved.CreatedAt, ReportResponse.From(saved.Report));
}

public sealed record ReportSummaryResponse(Guid Id, DateTimeOffset CreatedAt, string FieldName, string Region, decimal TotalValue)
{
    public static ReportSummaryResponse From(SavedReportSummary s) =>
        new(s.Id, s.CreatedAt, s.FieldName, s.Region, ReportResponse.Cents(s.TotalValue));
}

public sealed record ExplainResponse(ReportResponse Report, string Summary, string Model);

/// <summary>
/// What the model is shown: computed fields only. The field name and every other user-typed string stay out, so the prompt
/// cannot carry user-written instructions and the number check cannot be fed a figure through text. Region and nutrient
/// names are safe: the request validator only accepts values from the reference data.
/// </summary>
public sealed record ExplainInput(
    string Region,
    decimal Acres,
    DateOnly AcquisitionDate,
    DateOnly SampledOn,
    bool HistoryMissing,
    IReadOnlyList<NutrientLineResponse> Lines,
    decimal TotalValue,
    IReadOnlyList<string> Warnings,
    AmortizationResponse Amortization)
{
    public static ExplainInput From(ReportResponse r) =>
        new(r.Region, r.Acres, r.AcquisitionDate, r.SampledOn, r.HistoryMissing, r.Lines, r.TotalValue, r.Warnings, r.Amortization);
}
