using SoilReport.Domain;
using static SoilReport.Tests.Domain.TestData;

namespace SoilReport.Tests.Domain;

public class NutrientValueCalculatorTests
{
    private static NutrientLine Line(NutrientReport report, string code) => report.Lines.Single(l => l.Nutrient == code);

    [Fact]
    public void FieldLoad_IsAcreageWeightedAverageAcrossGridSamples()
    {
        // 30 ac at 10 ppm N (20 lb/ac) and 10 ac at 50 ppm N (100 lb/ac): (30*20 + 10*100) / 40 = 40 lb/ac
        var survey = Survey([Sample(30, n: 10, p: 0), Sample(10, n: 50, p: 0)], acres: 40);

        var report = NutrientValueCalculator.Calculate(survey, Reference());

        Assert.Equal(40m, Line(report, "N").CurrentPoundsPerAcre);
    }

    [Theory]
    [InlineData(10, 6, 20)]      // reference depth: 1 ppm = 2 lb/acre
    [InlineData(10, 9, 30)]      // deeper slice holds proportionally more
    [InlineData(40, 6.75, 90)]   // default grid depth 6.75 in: 40 * 2 * 6.75/6
    public void DepthFactor_ScalesPoundsPerAcrePerPpm(decimal ppm, decimal depth, decimal expectedPoundsPerAcre)
    {
        var report = NutrientValueCalculator.Calculate(Survey([Sample(10, ppm, 0, depth)], acres: 10), Reference());

        Assert.Equal(expectedPoundsPerAcre, Line(report, "N").CurrentPoundsPerAcre);
    }

    [Fact]
    public void DifferentDepthsAreConvertedToPoundsBeforeAveraging()
    {
        // 20 ac, 10 ppm at 6 in = 20 lb/ac; 20 ac, 10 ppm at 12 in = 40 lb/ac -> 30 lb/ac, not a ppm average
        var survey = Survey([Sample(20, 10, 0, 6m), Sample(20, 10, 0, 12m)], acres: 40);

        Assert.Equal(30m, Line(NutrientValueCalculator.Calculate(survey, Reference()), "N").CurrentPoundsPerAcre);
    }

    [Fact]
    public void Excess_IsLoadOverBaseline_TimesAcres_TimesPrice()
    {
        // N: 40 ppm * 2 = 80 lb/ac, baseline 50 -> excess 30 lb/ac * 10 ac = 300 lb * $1.00 (2022 price) = $300
        var survey = Survey([Sample(10, n: 40, p: 0)], acres: 10, acquired: new DateOnly(2023, 6, 1), sampledOn: new DateOnly(2023, 6, 2));

        var n = Line(NutrientValueCalculator.Calculate(survey, Reference()), "N");

        Assert.Equal(80m, n.PoundsPerAcreAtAcquisition);
        Assert.Equal(50m, n.BaselinePoundsPerAcre);
        Assert.Equal(30m, n.ExcessPoundsPerAcre);
        Assert.Equal(300m, n.ExcessTotalPounds);
        Assert.Equal(300m, n.Value);
        Assert.Null(n.Note);
    }

    [Fact]
    public void NoExcess_FloorsAtZero_AndSaysWhy_NeverHidden()
    {
        // P: 5 ppm * 2 = 10 lb/ac, baseline 20 -> below baseline: excess 0, value 0 (not negative)
        var report = NutrientValueCalculator.Calculate(Survey([Sample(10, n: 40, p: 5)], acres: 10), Reference());

        var p = Line(report, "P");

        Assert.Equal(0m, p.ExcessPoundsPerAcre);
        Assert.Equal(0m, p.Value);
        Assert.Equal("no excess over baseline", p.Note);
        Assert.Equal(2, report.Lines.Count);
    }

    [Theory]
    [InlineData("2021-12-31")]
    public void Price_BeforeAnyEffectiveDate_Throws(string acquired)
    {
        var survey = Survey([Sample(10, 40, 40)], acres: 10, acquired: DateOnly.Parse(acquired), sampledOn: DateOnly.Parse(acquired));

        var ex = Assert.Throws<InvalidOperationException>(() => NutrientValueCalculator.Calculate(survey, Reference()));

        Assert.Contains("No price", ex.Message);
    }

    [Theory]
    [InlineData("2022-01-01", 1.00)]   // effective date itself counts
    [InlineData("2023-12-31", 1.00)]   // latest effective date on or before acquisition
    [InlineData("2024-01-01", 9.00)]
    [InlineData("2030-05-05", 9.00)]
    public void Price_IsTheLatestEffectiveDateOnOrBeforeAcquisition(string acquired, double expected)
    {
        var date = DateOnly.Parse(acquired);
        var survey = Survey([Sample(10, 40, 0)], acres: 10, acquired: date, sampledOn: date);

        var n = Line(NutrientValueCalculator.Calculate(survey, Reference()), "N");

        Assert.Equal((decimal)expected, n.PricePerPound);
        Assert.Equal(date >= D2024 ? D2024 : D2022, n.PriceEffectiveDate);
    }

    [Fact]
    public void Hindcast_LoadAtAcquisition_IsCurrentMinusAppliedPlusRemoved()
    {
        // N current 80 lb/ac. Applied 30. Corn 100 bu * 0.5 lb/bu removes 50. -> 80 - 30 + 50 = 100
        var history = new[] { new HistoryYear(2023, "corn", 100m, ByCode(30, 0)) };
        var survey = Survey([Sample(10, n: 40, p: 0)], acres: 10, acquired: new DateOnly(2023, 4, 1), sampledOn: new DateOnly(2025, 3, 10), history: history);

        var n = Line(NutrientValueCalculator.Calculate(survey, Reference()), "N");

        Assert.Equal(80m, n.CurrentPoundsPerAcre);
        Assert.Equal(20m, n.AdjustmentPoundsPerAcre);
        Assert.Equal(100m, n.PoundsPerAcreAtAcquisition);
    }

    [Fact]
    public void Hindcast_SumsAcrossYears_AndFloorsLoadAtZero()
    {
        // P current 10 lb/ac; applied 25 + 25 = 50, no crop removal -> 10 - 50 would be -40, floored at 0 (adjustment -10)
        var history = new[]
        {
            new HistoryYear(2023, null, null, ByCode(0, 25)),
            new HistoryYear(2024, null, null, ByCode(0, 25)),
        };
        var survey = Survey([Sample(10, n: 0, p: 5)], acres: 10, acquired: new DateOnly(2023, 4, 1), sampledOn: new DateOnly(2025, 3, 10), history: history);

        var p = Line(NutrientValueCalculator.Calculate(survey, Reference()), "P");

        Assert.Equal(0m, p.PoundsPerAcreAtAcquisition);
        Assert.Equal(-10m, p.AdjustmentPoundsPerAcre);
    }

    [Fact]
    public void NoHistory_SamplingYearAcquisition_NoAdjustmentAndNotFlagged()
    {
        var report = NutrientValueCalculator.Calculate(Survey([Sample(10, 40, 40)], acres: 10), Reference());

        Assert.False(report.HistoryMissing);
        Assert.All(report.Lines, l => Assert.Equal(0m, l.AdjustmentPoundsPerAcre));
    }

    [Fact]
    public void NoHistory_OlderAcquisition_IsFlaggedHistoryMissing_AndAssumesNoChange()
    {
        var survey = Survey([Sample(10, 40, 40)], acres: 10, acquired: new DateOnly(2022, 6, 1), sampledOn: new DateOnly(2025, 3, 10));

        var report = NutrientValueCalculator.Calculate(survey, Reference());

        Assert.True(report.HistoryMissing);
        Assert.All(report.Lines, l => Assert.Equal(l.CurrentPoundsPerAcre, l.PoundsPerAcreAtAcquisition));
    }

    [Fact]
    public void WithHistory_OlderAcquisition_IsNotFlagged()
    {
        var history = new[] { new HistoryYear(2023, "corn", 100m, ByCode(0, 0)) };
        var survey = Survey([Sample(10, 40, 40)], acres: 10, acquired: new DateOnly(2022, 6, 1), sampledOn: new DateOnly(2025, 3, 10), history: history);

        Assert.False(NutrientValueCalculator.Calculate(survey, Reference()).HistoryMissing);
    }

    [Fact]
    public void UnknownCrop_Throws()
    {
        var history = new[] { new HistoryYear(2023, "kelp", 10m, ByCode(0, 0)) };
        var survey = Survey([Sample(10, 40, 40)], acres: 10, acquired: new DateOnly(2023, 1, 1), sampledOn: new DateOnly(2025, 3, 10), history: history);

        Assert.Throws<InvalidOperationException>(() => NutrientValueCalculator.Calculate(survey, Reference()));
    }

    [Fact]
    public void Amortization_IsStraightLineOverTheConfiguredYears()
    {
        // total $300 over 3 years -> 100 per year, remaining 200, 100, 0
        var survey = Survey([Sample(10, n: 40, p: 0)], acres: 10, acquired: new DateOnly(2023, 6, 1), sampledOn: new DateOnly(2023, 6, 2), amortizationYears: 3);

        var schedule = NutrientValueCalculator.Calculate(survey, Reference()).Amortization;

        Assert.Equal([100m, 100m, 100m], schedule.Select(e => e.Amount));
        Assert.Equal([200m, 100m, 0m], schedule.Select(e => e.Remaining));
    }

    [Fact]
    public void North80_MatchesTheHandComputedReport()
    {
        // The seeded field. 8 grid points x 10 ac, 6.75 in (factor 2.25 lb/ac per ppm). Mean ppm N 32, P 40, K 160, S 12, Zn 2.0.
        // Current lb/ac:        N 72    P 90    K 360   S 27   Zn 4.5
        // History (2023 corn 200 bu, 2024 soybeans 60 bu), applied totals N 180 P 100 K 100 S 22 Zn 0.5,
        // removed N 340 P 118 K 134 S 28 Zn 0.45 -> load at acquisition: N 232 P 108 K 394 S 33 Zn 4.45
        // Baseline lb/ac:       N 250   P 80    K 300   S 40   Zn 4.0
        // Excess lb/ac:         N 0     P 28    K 94    S 0    Zn 0.45   x 80 ac = P 2,240  K 7,520  Zn 36 lb
        // 2022-01-01 prices:    P $0.85 K $0.60 Zn $1.50 -> $1,904.00 + $4,512.00 + $54.00 = $6,470.00
        var report = NutrientValueCalculator.Calculate(North80.Survey(), North80.Reference());

        Assert.Equal(new[] { 72m, 90m, 360m, 27m, 4.5m }, report.Lines.Select(l => l.CurrentPoundsPerAcre));
        Assert.Equal(new[] { 232m, 108m, 394m, 33m, 4.45m }, report.Lines.Select(l => l.PoundsPerAcreAtAcquisition));
        Assert.Equal(new[] { 0m, 28m, 94m, 0m, 0.45m }, report.Lines.Select(l => l.ExcessPoundsPerAcre));
        Assert.Equal(new[] { 0m, 1904m, 4512m, 0m, 54m }, report.Lines.Select(l => l.Value));
        Assert.Equal(6470m, report.TotalValue);
        Assert.False(report.HistoryMissing);
        Assert.Equal([1617.5m, 1617.5m, 1617.5m, 1617.5m], report.Amortization.Select(e => e.Amount));
        Assert.Equal("no excess over baseline", Line(report, "N").Note);
        Assert.Equal("no excess over baseline", Line(report, "S").Note);
    }
}
