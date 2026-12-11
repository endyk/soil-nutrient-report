using System.Text.Json;
using SoilReport.Application;
using SoilReport.Domain;

namespace SoilReport.Api.Infrastructure;

/// <summary>Reads prices once at construction and fails fast if the file is missing or incomplete.</summary>
public sealed class JsonFilePriceProvider : INutrientPriceProvider
{
    private sealed record PriceFile(Dictionary<string, decimal>? PricesPerPound);

    private readonly IReadOnlyDictionary<Nutrient, decimal> _prices;

    public JsonFilePriceProvider(string path)
    {
        if (!File.Exists(path)) throw new FileNotFoundException("Price configuration file not found.", path);

        var file = JsonSerializer.Deserialize<PriceFile>(File.ReadAllText(path), new JsonSerializerOptions(JsonSerializerDefaults.Web))
            ?? throw new InvalidOperationException($"Price file '{path}' is empty.");
        var raw = file.PricesPerPound
            ?? throw new InvalidOperationException($"Price file '{path}' has no 'pricesPerPound' section.");

        var prices = new Dictionary<Nutrient, decimal>();
        foreach (var nutrient in Enum.GetValues<Nutrient>())
        {
            if (!raw.TryGetValue(nutrient.ToString(), out var price))
                throw new InvalidOperationException($"Price file '{path}' has no price for {nutrient}.");
            if (price < 0)
                throw new InvalidOperationException($"Price for {nutrient} must not be negative.");
            prices[nutrient] = price;
        }

        _prices = prices;
    }

    public IReadOnlyDictionary<Nutrient, decimal> GetPricesPerPound() => _prices;
}
