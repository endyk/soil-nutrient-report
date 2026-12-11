namespace SoilReport.Domain;

public sealed record NutrientLine(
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
    decimal Value)
{
    public const string NoExcessNote = "no excess over baseline";

    /// <summary>Why a row is worth $0. Rows are never hidden.</summary>
    public string? Note => ExcessPoundsPerAcre == 0 ? NoExcessNote : null;
}

public sealed record AmortizationEntry(int Year, decimal Amount, decimal Remaining);

public sealed record NutrientReport(
    string FieldName,
    string Region,
    decimal Acres,
    DateOnly AcquisitionDate,
    DateOnly SampledOn,
    bool HistoryMissing,
    int AmortizationYears,
    IReadOnlyList<NutrientLine> Lines)
{
    public decimal TotalValue => Lines.Sum(l => l.Value);

    /// <summary>Illustrative straight-line schedule of <see cref="TotalValue"/>, unrounded.</summary>
    public IReadOnlyList<AmortizationEntry> Amortization
    {
        get
        {
            var annual = TotalValue / AmortizationYears;
            return Enumerable.Range(1, AmortizationYears)
                .Select(year => new AmortizationEntry(year, annual, TotalValue - annual * year))
                .ToList();
        }
    }
}
