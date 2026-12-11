namespace SoilReport.Domain;

/// <summary>
/// The only place the arithmetic lives. Pure: no I/O, no rounding (rounding happens at the API edge).
/// Rule of thumb: a 6-inch acre slice of soil weighs about 2,000,000 lb, so 1 ppm is about 2 lb/acre,
/// and the figure scales linearly with sample depth.
/// </summary>
public static class NutrientValueCalculator
{
    private const decimal ReferenceDepthInches = 6m;
    private const decimal PoundsPerAcrePerPpmAtReferenceDepth = 2m;

    public static NutrientReport Calculate(SoilSample sample, IReadOnlyDictionary<Nutrient, decimal> pricesPerPound)
    {
        ArgumentNullException.ThrowIfNull(sample);
        ArgumentNullException.ThrowIfNull(pricesPerPound);
        if (sample.Acres <= 0) throw new ArgumentOutOfRangeException(nameof(sample), sample.Acres, "Acres must be greater than zero.");
        if (sample.SampleDepthInches <= 0) throw new ArgumentOutOfRangeException(nameof(sample), sample.SampleDepthInches, "Sample depth must be greater than zero.");

        var lines = Enum.GetValues<Nutrient>()
            .Select(nutrient => CalculateLine(sample, nutrient, pricesPerPound))
            .ToList();

        return new NutrientReport(sample.FieldName, sample.Acres, sample.SampleDepthInches, lines);
    }

    private static NutrientLine CalculateLine(SoilSample sample, Nutrient nutrient, IReadOnlyDictionary<Nutrient, decimal> prices)
    {
        if (!sample.PpmByNutrient.TryGetValue(nutrient, out var ppm))
            throw new InvalidOperationException($"No ppm reading supplied for {nutrient}.");
        if (!prices.TryGetValue(nutrient, out var pricePerPound))
            throw new InvalidOperationException($"No price configured for {nutrient}.");
        if (ppm < 0) throw new ArgumentOutOfRangeException(nameof(sample), ppm, $"{nutrient} ppm must not be negative.");

        var poundsPerAcre = ppm * (sample.SampleDepthInches / ReferenceDepthInches) * PoundsPerAcrePerPpmAtReferenceDepth;
        var totalPounds = poundsPerAcre * sample.Acres;
        return new NutrientLine(nutrient, ppm, poundsPerAcre, totalPounds, pricePerPound, totalPounds * pricePerPound);
    }
}
