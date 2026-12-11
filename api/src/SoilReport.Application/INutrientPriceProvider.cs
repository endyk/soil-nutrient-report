using SoilReport.Domain;

namespace SoilReport.Application;

public interface INutrientPriceProvider
{
    /// <summary>USD per pound for every <see cref="Nutrient"/>. Implementations throw if any is unavailable.</summary>
    IReadOnlyDictionary<Nutrient, decimal> GetPricesPerPound();
}
