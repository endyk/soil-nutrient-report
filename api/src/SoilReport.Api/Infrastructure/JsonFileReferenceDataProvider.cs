using System.Text.Json;
using SoilReport.Application;
using SoilReport.Domain;

namespace SoilReport.Api.Infrastructure;

/// <summary>Reads the reference data once at construction; a missing file or a gap in it fails startup.</summary>
public sealed class JsonFileReferenceDataProvider : IReferenceDataProvider
{
    private sealed record RegionFile(Dictionary<string, decimal>? BaselinePoundsPerAcre);
    private sealed record PriceFile(DateOnly EffectiveDate, Dictionary<string, decimal>? PricePerPound);
    private sealed record CropFile(string? YieldUnit, Dictionary<string, decimal>? RemovalPoundsPerUnit);
    private sealed record ReferenceFile(
        List<NutrientDefinition>? Nutrients,
        Dictionary<string, RegionFile>? Regions,
        Dictionary<string, List<PriceFile>>? Prices,
        Dictionary<string, CropFile>? Crops);

    private readonly ReferenceData _data;

    public JsonFileReferenceDataProvider(string path)
    {
        if (!File.Exists(path)) throw new FileNotFoundException("Reference data file not found.", path);

        var file = JsonSerializer.Deserialize<ReferenceFile>(File.ReadAllText(path), new JsonSerializerOptions(JsonSerializerDefaults.Web))
            ?? throw new InvalidOperationException($"Reference data file '{path}' is empty.");

        _data = new ReferenceData(
            file.Nutrients ?? throw Missing(path, "nutrients"),
            (file.Regions ?? throw Missing(path, "regions")).ToDictionary(
                r => r.Key,
                r => (IReadOnlyDictionary<string, decimal>)(r.Value.BaselinePoundsPerAcre ?? throw Missing(path, $"regions.{r.Key}.baselinePoundsPerAcre"))),
            (file.Prices ?? throw Missing(path, "prices")).ToDictionary(
                r => r.Key,
                r => (IReadOnlyList<PricePoint>)r.Value
                    .Select(p => new PricePoint(p.EffectiveDate, p.PricePerPound ?? throw Missing(path, $"prices.{r.Key}.pricePerPound")))
                    .ToList()),
            (file.Crops ?? throw Missing(path, "crops")).ToDictionary(
                c => c.Key,
                c => new CropRemoval(c.Key, c.Value.YieldUnit ?? throw Missing(path, $"crops.{c.Key}.yieldUnit"),
                    c.Value.RemovalPoundsPerUnit ?? throw Missing(path, $"crops.{c.Key}.removalPoundsPerUnit"))));
    }

    public ReferenceData Get() => _data;

    private static InvalidOperationException Missing(string path, string section) => new($"Reference data file '{path}' has no '{section}'.");
}
