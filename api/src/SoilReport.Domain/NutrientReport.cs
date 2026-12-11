namespace SoilReport.Domain;

public sealed record NutrientLine(
    Nutrient Nutrient,
    decimal Ppm,
    decimal PoundsPerAcre,
    decimal TotalPounds,
    decimal PricePerPound,
    decimal Value);

public sealed record NutrientReport(string FieldName, decimal Acres, decimal SampleDepthInches, IReadOnlyList<NutrientLine> Lines)
{
    public decimal TotalValue => Lines.Sum(l => l.Value);
}
