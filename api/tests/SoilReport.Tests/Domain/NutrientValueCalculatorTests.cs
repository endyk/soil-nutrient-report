using SoilReport.Domain;

namespace SoilReport.Tests.Domain;

public class NutrientValueCalculatorTests
{
    private static readonly IReadOnlyDictionary<Nutrient, decimal> Prices = new Dictionary<Nutrient, decimal>
    {
        [Nutrient.Nitrogen] = 0.60m,
        [Nutrient.Phosphorus] = 0.80m,
        [Nutrient.Potassium] = 0.45m,
    };

    private static SoilSample Sample(decimal acres = 100, decimal depth = 6, decimal n = 20, decimal p = 30, decimal k = 150) =>
        new("North 40", acres, depth, new Dictionary<Nutrient, decimal>
        {
            [Nutrient.Nitrogen] = n,
            [Nutrient.Phosphorus] = p,
            [Nutrient.Potassium] = k,
        });

    private static NutrientLine Line(NutrientReport report, Nutrient nutrient) =>
        report.Lines.Single(l => l.Nutrient == nutrient);

    [Fact]
    public void SixInchSample_OnePpmIsTwoPoundsPerAcre()
    {
        var report = NutrientValueCalculator.Calculate(Sample(), Prices);

        Assert.Equal(40m, Line(report, Nutrient.Nitrogen).PoundsPerAcre);
        Assert.Equal(60m, Line(report, Nutrient.Phosphorus).PoundsPerAcre);
        Assert.Equal(300m, Line(report, Nutrient.Potassium).PoundsPerAcre);
    }

    [Theory]
    [InlineData(3, 20)]
    [InlineData(6, 40)]
    [InlineData(12, 80)]
    public void PoundsPerAcre_ScalesLinearlyWithSampleDepth(decimal depthInches, decimal expectedLbPerAcre)
    {
        var report = NutrientValueCalculator.Calculate(Sample(depth: depthInches), Prices);

        Assert.Equal(expectedLbPerAcre, Line(report, Nutrient.Nitrogen).PoundsPerAcre);
    }

    [Fact]
    public void TotalPounds_IsPoundsPerAcreTimesAcres()
    {
        var report = NutrientValueCalculator.Calculate(Sample(acres: 100), Prices);

        Assert.Equal(4_000m, Line(report, Nutrient.Nitrogen).TotalPounds);
        Assert.Equal(6_000m, Line(report, Nutrient.Phosphorus).TotalPounds);
        Assert.Equal(30_000m, Line(report, Nutrient.Potassium).TotalPounds);
    }

    [Fact]
    public void Value_IsTotalPoundsTimesPricePerPound_AndCarriesPriceOnTheLine()
    {
        var report = NutrientValueCalculator.Calculate(Sample(), Prices);

        var n = Line(report, Nutrient.Nitrogen);
        Assert.Equal(0.60m, n.PricePerPound);
        Assert.Equal(2_400m, n.Value);
        Assert.Equal(4_800m, Line(report, Nutrient.Phosphorus).Value);
        Assert.Equal(13_500m, Line(report, Nutrient.Potassium).Value);
    }

    [Fact]
    public void TotalValue_IsSumOfLineValues()
    {
        var report = NutrientValueCalculator.Calculate(Sample(), Prices);

        Assert.Equal(20_700m, report.TotalValue);
    }

    [Fact]
    public void ZeroPpm_YieldsZeroValue()
    {
        var report = NutrientValueCalculator.Calculate(Sample(n: 0), Prices);

        Assert.Equal(0m, Line(report, Nutrient.Nitrogen).Value);
    }

    [Fact]
    public void Calculation_DoesNotRoundIntermediateValues()
    {
        var report = NutrientValueCalculator.Calculate(Sample(acres: 0.333m, n: 1.111m), Prices);

        Assert.Equal(1.111m * 2m * 0.333m * 0.60m, Line(report, Nutrient.Nitrogen).Value);
    }

    [Fact]
    public void MissingPrice_Throws_NoSilentFallback()
    {
        var prices = Prices.Where(kv => kv.Key != Nutrient.Potassium).ToDictionary();

        var ex = Assert.Throws<InvalidOperationException>(() => NutrientValueCalculator.Calculate(Sample(), prices));
        Assert.Contains("Potassium", ex.Message);
    }

    [Fact]
    public void MissingPpm_Throws_NoSilentFallback()
    {
        var sample = new SoilSample("F", 10, 6, new Dictionary<Nutrient, decimal> { [Nutrient.Nitrogen] = 10 });

        var ex = Assert.Throws<InvalidOperationException>(() => NutrientValueCalculator.Calculate(sample, Prices));
        Assert.Contains("Phosphorus", ex.Message);
    }

    [Theory]
    [InlineData(0, 6)]
    [InlineData(-1, 6)]
    [InlineData(10, 0)]
    public void NonPositiveAcresOrDepth_Throws(decimal acres, decimal depth)
    {
        Assert.Throws<ArgumentOutOfRangeException>(() =>
            NutrientValueCalculator.Calculate(Sample(acres: acres, depth: depth), Prices));
    }

    [Fact]
    public void NegativePpm_Throws()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() =>
            NutrientValueCalculator.Calculate(Sample(k: -1), Prices));
    }
}
