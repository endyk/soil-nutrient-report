using SoilReport.Api.Infrastructure;
using SoilReport.Domain;

namespace SoilReport.Tests.Api;

public class JsonFilePriceProviderTests : IDisposable
{
    private readonly string _path = Path.Combine(Path.GetTempPath(), $"prices-{Guid.NewGuid():N}.json");

    public void Dispose() => File.Delete(_path);

    [Fact]
    public void Loads_AllNutrientPrices()
    {
        File.WriteAllText(_path, """{ "pricesPerPound": { "Nitrogen": 0.5, "Phosphorus": 0.7, "Potassium": 0.4 } }""");

        var prices = new JsonFilePriceProvider(_path).GetPricesPerPound();

        Assert.Equal(0.7m, prices[Nutrient.Phosphorus]);
    }

    [Fact]
    public void MissingFile_Throws()
    {
        Assert.Throws<FileNotFoundException>(() => new JsonFilePriceProvider(_path));
    }

    [Fact]
    public void MissingNutrient_Throws()
    {
        File.WriteAllText(_path, """{ "pricesPerPound": { "Nitrogen": 0.5, "Phosphorus": 0.7 } }""");

        var ex = Assert.Throws<InvalidOperationException>(() => new JsonFilePriceProvider(_path));
        Assert.Contains("Potassium", ex.Message);
    }

    [Fact]
    public void NegativePrice_Throws()
    {
        File.WriteAllText(_path, """{ "pricesPerPound": { "Nitrogen": -1, "Phosphorus": 0.7, "Potassium": 0.4 } }""");

        Assert.Throws<InvalidOperationException>(() => new JsonFilePriceProvider(_path));
    }
}
