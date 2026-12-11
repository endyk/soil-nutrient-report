using SoilReport.Domain;

namespace SoilReport.Api.Contracts;

public sealed record NutrientLineResponse(
    Nutrient Nutrient,
    decimal Ppm,
    decimal PoundsPerAcre,
    decimal TotalPounds,
    decimal PricePerPound,
    decimal Value);

public sealed record ReportResponse(
    string FieldName,
    decimal Acres,
    decimal SampleDepthInches,
    IReadOnlyList<NutrientLineResponse> Lines,
    decimal TotalValue,
    string Disclaimer)
{
    public const string DisclaimerText = "Illustrative calculation with synthetic prices. Not agronomic, financial or tax advice.";

    /// <summary>Money is rounded to cents here, at the edge, and nowhere else.</summary>
    public static ReportResponse From(NutrientReport report) => new(
        report.FieldName,
        report.Acres,
        report.SampleDepthInches,
        report.Lines
            .Select(l => new NutrientLineResponse(l.Nutrient, l.Ppm, l.PoundsPerAcre, l.TotalPounds, l.PricePerPound, Cents(l.Value)))
            .ToList(),
        Cents(report.TotalValue),
        DisclaimerText);

    private static decimal Cents(decimal value) => Math.Round(value, 2, MidpointRounding.AwayFromZero);
}
