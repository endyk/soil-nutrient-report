using SoilReport.Application;
using SoilReport.Domain;

namespace SoilReport.Tests.Application;

public class SoilReportServiceTests
{
    private sealed class FixedPrices(IReadOnlyDictionary<Nutrient, decimal> prices) : INutrientPriceProvider
    {
        public IReadOnlyDictionary<Nutrient, decimal> GetPricesPerPound() => prices;
    }

    private static SoilReportService Service() => new(new FixedPrices(new Dictionary<Nutrient, decimal>
    {
        [Nutrient.Nitrogen] = 0.60m,
        [Nutrient.Phosphorus] = 0.80m,
        [Nutrient.Potassium] = 0.45m,
    }));

    [Fact]
    public void Generate_UsesPricesFromProvider_AndSixInchDefault()
    {
        var report = Service().Generate(new ReportRequest("North 40", 100m, null, 20m, 30m, 150m));

        Assert.Equal(6m, report.SampleDepthInches);
        Assert.Equal(20_700m, report.TotalValue);
    }

    [Fact]
    public void Generate_InvalidRequest_ThrowsWithFieldErrors()
    {
        var ex = Assert.Throws<RequestValidationException>(() =>
            Service().Generate(new ReportRequest("North 40", 0m, 6m, 20m, 30m, 150m)));

        Assert.Contains("acres", ex.Errors.Keys);
    }

    [Fact]
    public void Generate_TrimsFieldName()
    {
        var report = Service().Generate(new ReportRequest("  North 40  ", 1m, 6m, 1m, 1m, 1m));

        Assert.Equal("North 40", report.FieldName);
    }
}
