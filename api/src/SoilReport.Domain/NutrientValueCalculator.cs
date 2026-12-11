namespace SoilReport.Domain;

/// <summary>
/// The only place the arithmetic lives. Pure: no I/O, no rounding (rounding happens at the API edge).
/// A 6-inch acre slice of soil weighs about 2,000,000 lb, so 1 ppm is about 2 lb/acre at 6 in, and the
/// figure scales linearly with sample depth. Everything here is synthetic and illustrative.
/// </summary>
public static class NutrientValueCalculator
{
    private const decimal ReferenceDepthInches = 6m;
    private const decimal PoundsPerAcrePerPpmAtReferenceDepth = 2m;

    public static NutrientReport Calculate(FieldSurvey survey, ReferenceData reference)
    {
        ArgumentNullException.ThrowIfNull(survey);
        ArgumentNullException.ThrowIfNull(reference);
        if (survey.Acres <= 0) throw new ArgumentOutOfRangeException(nameof(survey), survey.Acres, "Acres must be greater than zero.");
        if (survey.Samples.Count == 0) throw new ArgumentException("At least one grid sample is required.", nameof(survey));
        if (survey.Samples.Any(s => s.GridAcres <= 0 || s.DepthInches <= 0))
            throw new ArgumentException("Grid acres and sample depth must be greater than zero.", nameof(survey));
        if (survey.AmortizationYears < 1) throw new ArgumentOutOfRangeException(nameof(survey), survey.AmortizationYears, "Amortization years must be at least 1.");
        if (!reference.HasRegion(survey.Region)) throw new InvalidOperationException($"Unknown region '{survey.Region}'.");

        var historyMissing = survey.History.Count == 0 && survey.AcquisitionDate.Year < survey.SampledOn.Year;
        var lines = reference.Nutrients.Select(n => CalculateLine(survey, reference, n)).ToList();

        return new NutrientReport(survey.Name, survey.Region, survey.Acres, survey.AcquisitionDate, survey.SampledOn,
            historyMissing, survey.AmortizationYears, lines);
    }

    private static NutrientLine CalculateLine(FieldSurvey survey, ReferenceData reference, NutrientDefinition nutrient)
    {
        var current = CurrentPoundsPerAcre(survey, nutrient.Code);
        var applied = survey.History.Sum(y => y.AppliedPoundsPerAcre.GetValueOrDefault(nutrient.Code));
        var removed = survey.History.Sum(y => RemovedPoundsPerAcre(reference, y, nutrient.Code));

        var atAcquisition = Math.Max(0m, current - applied + removed);
        var baseline = reference.BaselinePoundsPerAcre(survey.Region, nutrient.Code);
        var excess = Math.Max(0m, atAcquisition - baseline);
        var excessTotal = excess * survey.Acres;

        if (!reference.TryGetPrice(survey.Region, nutrient.Code, survey.AcquisitionDate, out var price, out var effective))
            throw new InvalidOperationException(
                $"No price for {nutrient.Code} in region '{survey.Region}' on {survey.AcquisitionDate:yyyy-MM-dd} (earliest price date {reference.EarliestPriceDate(survey.Region):yyyy-MM-dd}).");

        return new NutrientLine(nutrient.Code, nutrient.Name, current, atAcquisition - current, atAcquisition, baseline,
            excess, excessTotal, price, effective, excessTotal * price);
    }

    /// <summary>Acreage-weighted average of each grid cell's pounds per acre.</summary>
    private static decimal CurrentPoundsPerAcre(FieldSurvey survey, string nutrient)
    {
        decimal weighted = 0, acres = 0;
        foreach (var sample in survey.Samples)
        {
            if (!sample.PpmByNutrient.TryGetValue(nutrient, out var ppm))
                throw new InvalidOperationException($"A grid sample has no ppm reading for {nutrient}.");
            if (ppm < 0) throw new ArgumentOutOfRangeException(nameof(survey), ppm, $"{nutrient} ppm must not be negative.");
            var poundsPerAcre = ppm * PoundsPerAcrePerPpmAtReferenceDepth * (sample.DepthInches / ReferenceDepthInches);
            weighted += poundsPerAcre * sample.GridAcres;
            acres += sample.GridAcres;
        }
        return weighted / acres;
    }

    private static decimal RemovedPoundsPerAcre(ReferenceData reference, HistoryYear year, string nutrient)
    {
        if (year.Crop is null) return 0m;
        var yield = year.YieldPerAcre ?? throw new InvalidOperationException($"History year {year.Year} names crop '{year.Crop}' but no yield.");
        return reference.RemovalPoundsPerAcre(year.Crop, nutrient, yield);
    }
}
