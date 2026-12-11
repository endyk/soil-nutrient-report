namespace SoilReport.Domain;

public sealed record NutrientDefinition(string Code, string Name);

/// <summary>$/lb for every nutrient from <see cref="EffectiveDate"/> until the next price point.</summary>
public sealed record PricePoint(DateOnly EffectiveDate, IReadOnlyDictionary<string, decimal> PricePerPound);

/// <summary>Nutrient removed per unit of crop yield (for example lb of N per bushel).</summary>
public sealed record CropRemoval(string Crop, string YieldUnit, IReadOnlyDictionary<string, decimal> PoundsPerYieldUnit);

/// <summary>
/// Synthetic agronomy reference data: which nutrients exist, the per-region baseline and price list, and per-crop
/// removal coefficients. Validated on construction so a gap fails at startup, never in the middle of a report.
/// </summary>
public sealed class ReferenceData
{
    private readonly IReadOnlyDictionary<string, IReadOnlyDictionary<string, decimal>> _baselines;
    private readonly IReadOnlyDictionary<string, IReadOnlyList<PricePoint>> _prices;
    private readonly IReadOnlyDictionary<string, CropRemoval> _crops;

    public ReferenceData(
        IReadOnlyList<NutrientDefinition> nutrients,
        IReadOnlyDictionary<string, IReadOnlyDictionary<string, decimal>> baselinePoundsPerAcreByRegion,
        IReadOnlyDictionary<string, IReadOnlyList<PricePoint>> pricesByRegion,
        IReadOnlyDictionary<string, CropRemoval> crops)
    {
        if (nutrients.Count == 0) throw new InvalidOperationException("Reference data defines no nutrients.");
        if (nutrients.Select(n => n.Code).Distinct(StringComparer.OrdinalIgnoreCase).Count() != nutrients.Count)
            throw new InvalidOperationException("Reference data nutrient codes must be unique.");
        if (baselinePoundsPerAcreByRegion.Count == 0) throw new InvalidOperationException("Reference data defines no regions.");

        Nutrients = nutrients;
        _baselines = baselinePoundsPerAcreByRegion.ToDictionary(r => r.Key, r => r.Value, StringComparer.OrdinalIgnoreCase);
        _prices = pricesByRegion.ToDictionary(r => r.Key, r => (IReadOnlyList<PricePoint>)r.Value.OrderBy(p => p.EffectiveDate).ToList(), StringComparer.OrdinalIgnoreCase);
        _crops = crops.ToDictionary(c => c.Key, c => c.Value, StringComparer.OrdinalIgnoreCase);

        foreach (var (region, baseline) in _baselines)
        {
            RequireAllNutrients(baseline.Keys, $"baseline for region '{region}'");
            if (baseline.Values.Any(v => v < 0)) throw new InvalidOperationException($"Baseline for region '{region}' must not be negative.");
            if (!_prices.TryGetValue(region, out var points) || points.Count == 0)
                throw new InvalidOperationException($"Region '{region}' has no price list.");
            foreach (var point in points)
            {
                RequireAllNutrients(point.PricePerPound.Keys, $"price list for region '{region}' effective {point.EffectiveDate:yyyy-MM-dd}");
                if (point.PricePerPound.Values.Any(v => v < 0)) throw new InvalidOperationException($"Prices for region '{region}' must not be negative.");
            }
        }
        foreach (var region in _prices.Keys.Where(r => !_baselines.ContainsKey(r)))
            throw new InvalidOperationException($"Price list names region '{region}' which has no baseline.");
        foreach (var (crop, removal) in _crops)
            RequireAllNutrients(removal.PoundsPerYieldUnit.Keys, $"removal coefficients for crop '{crop}'");
    }

    public IReadOnlyList<NutrientDefinition> Nutrients { get; }
    public IReadOnlyCollection<string> Regions => _baselines.Keys.ToList();
    public IReadOnlyCollection<string> Crops => _crops.Keys.ToList();

    public bool HasRegion(string region) => _baselines.ContainsKey(region);
    public bool HasCrop(string crop) => _crops.ContainsKey(crop);

    public decimal BaselinePoundsPerAcre(string region, string nutrient) =>
        _baselines.TryGetValue(region, out var baseline) && baseline.TryGetValue(nutrient, out var value)
            ? value
            : throw new InvalidOperationException($"No baseline for {nutrient} in region '{region}'.");

    /// <summary>The price in effect on <paramref name="date"/>: the latest price point effective on or before it.</summary>
    public bool TryGetPrice(string region, string nutrient, DateOnly date, out decimal pricePerPound, out DateOnly effectiveDate)
    {
        pricePerPound = 0;
        effectiveDate = default;
        if (!_prices.TryGetValue(region, out var points)) return false;
        var point = points.LastOrDefault(p => p.EffectiveDate <= date);
        if (point is null || !point.PricePerPound.TryGetValue(nutrient, out pricePerPound)) return false;
        effectiveDate = point.EffectiveDate;
        return true;
    }

    public DateOnly EarliestPriceDate(string region) => _prices[region][0].EffectiveDate;

    public decimal RemovalPoundsPerAcre(string crop, string nutrient, decimal yieldPerAcre) =>
        _crops.TryGetValue(crop, out var removal) && removal.PoundsPerYieldUnit.TryGetValue(nutrient, out var perUnit)
            ? yieldPerAcre * perUnit
            : throw new InvalidOperationException($"No removal coefficient for {nutrient} in crop '{crop}'.");

    private void RequireAllNutrients(IEnumerable<string> keys, string what)
    {
        var present = keys.ToHashSet(StringComparer.OrdinalIgnoreCase);
        var missing = Nutrients.Select(n => n.Code).Where(c => !present.Contains(c)).ToList();
        if (missing.Count > 0) throw new InvalidOperationException($"Reference data {what} is missing: {string.Join(", ", missing)}.");
    }
}
