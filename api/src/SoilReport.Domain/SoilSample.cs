namespace SoilReport.Domain;

/// <summary>One field's soil test: size, sample depth and a ppm reading per nutrient.</summary>
public sealed record SoilSample(
    string FieldName,
    decimal Acres,
    decimal SampleDepthInches,
    IReadOnlyDictionary<Nutrient, decimal> PpmByNutrient);
