namespace SoilReport.Domain;

/// <summary>One grid cell of a field: where it was sampled, how much land it represents, how deep, and ppm per nutrient code.</summary>
public sealed record GridSample(
    decimal Latitude,
    decimal Longitude,
    decimal GridAcres,
    decimal DepthInches,
    IReadOnlyDictionary<string, decimal> PpmByNutrient);

/// <summary>
/// One crop year since acquisition. A nutrient missing from <see cref="AppliedPoundsPerAcre"/> means none was applied.
/// A null <see cref="Crop"/> is a fallow year with no removal.
/// </summary>
public sealed record HistoryYear(
    int Year,
    string? Crop,
    decimal? YieldPerAcre,
    IReadOnlyDictionary<string, decimal> AppliedPoundsPerAcre);

/// <summary>Everything the calculation needs about one field.</summary>
public sealed record FieldSurvey(
    string Name,
    string Region,
    decimal Acres,
    DateOnly AcquisitionDate,
    DateOnly SampledOn,
    int AmortizationYears,
    IReadOnlyList<GridSample> Samples,
    IReadOnlyList<HistoryYear> History);
