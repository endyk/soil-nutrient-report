using SoilReport.Application;
using SoilReport.Tests.Domain;

namespace SoilReport.Tests.Application;

public class ReportRequestValidatorTests
{
    private static readonly SoilReport.Domain.ReferenceData Reference = TestData.Reference();

    private static Dictionary<string, decimal?> Ppm(decimal n = 10, decimal p = 10) => new() { ["N"] = n, ["P"] = p };

    private static SampleRequest Sample(decimal acres = 10, decimal lat = 41, decimal lon = -93, decimal? depth = null, Dictionary<string, decimal?>? ppm = null) =>
        new(lat, lon, acres, depth, ppm ?? Ppm());

    private static ReportRequest Valid(
        IReadOnlyList<SampleRequest>? samples = null,
        decimal acres = 10,
        IReadOnlyList<HistoryRequest>? history = null,
        DateOnly? acquired = null,
        string region = "Plains") =>
        new("Field", region, acres, acquired ?? new DateOnly(2025, 3, 1), new DateOnly(2025, 3, 10), null, samples ?? [Sample()], history);

    [Fact]
    public void ValidRequest_HasNoErrors() => Assert.Empty(ReportRequestValidator.Validate(Valid(), Reference));

    [Fact]
    public void MissingTopLevelFields_AreAllReported()
    {
        var errors = ReportRequestValidator.Validate(new ReportRequest(null, null, null, null, null, null, null, null), Reference);

        foreach (var key in new[] { "fieldName", "region", "acres", "acquisitionDate", "sampledOn", "samples" })
            Assert.True(errors.ContainsKey(key), $"expected an error for {key}");
    }

    [Fact]
    public void UnknownRegion_IsRejected() =>
        Assert.True(ReportRequestValidator.Validate(Valid(region: "Mars"), Reference).ContainsKey("region"));

    [Theory]
    [InlineData(91, 0, "samples[0].latitude")]
    [InlineData(-91, 0, "samples[0].latitude")]
    [InlineData(0, 181, "samples[0].longitude")]
    [InlineData(0, -181, "samples[0].longitude")]
    public void GpsOutOfRange_IsRejected(decimal lat, decimal lon, string key) =>
        Assert.True(ReportRequestValidator.Validate(Valid([Sample(lat: lat, lon: lon)]), Reference).ContainsKey(key));

    [Fact]
    public void GridAcresMustSumToFieldAcresWithinTolerance()
    {
        // 2% of 100 ac = 2 ac
        Assert.Empty(ReportRequestValidator.Validate(Valid([Sample(51), Sample(50)], acres: 100), Reference));
        Assert.Empty(ReportRequestValidator.Validate(Valid([Sample(49), Sample(49.5m)], acres: 100), Reference));
        Assert.True(ReportRequestValidator.Validate(Valid([Sample(40), Sample(50)], acres: 100), Reference).ContainsKey("samples"));
        Assert.True(ReportRequestValidator.Validate(Valid([Sample(60), Sample(50)], acres: 100), Reference).ContainsKey("samples"));
    }

    [Fact]
    public void MissingNegativeOrUnknownPpm_IsRejectedPerNutrient()
    {
        var sample = Sample(ppm: new() { ["N"] = -1, ["Q"] = 5 });

        var errors = ReportRequestValidator.Validate(Valid([sample]), Reference);

        Assert.True(errors.ContainsKey("samples[0].ppm.N"));   // negative
        Assert.True(errors.ContainsKey("samples[0].ppm.P"));   // missing
        Assert.True(errors.ContainsKey("samples[0].ppm.Q"));   // unknown nutrient
    }

    [Fact]
    public void NonPositiveDepth_IsRejected() =>
        Assert.True(ReportRequestValidator.Validate(Valid([Sample(depth: 0)]), Reference).ContainsKey("samples[0].depthInches"));

    [Fact]
    public void AcquisitionBeforeEveryPriceDate_ExplainsTheMissingPrice()
    {
        var errors = ReportRequestValidator.Validate(Valid(acquired: new DateOnly(2020, 1, 1)), Reference);

        Assert.Contains("2022-01-01", errors["acquisitionDate"].Single());
    }

    [Fact]
    public void AcquisitionAfterSampling_IsRejected() =>
        Assert.True(ReportRequestValidator.Validate(Valid(acquired: new DateOnly(2026, 1, 1)), Reference).ContainsKey("acquisitionDate"));

    [Fact]
    public void HistoryRules_AreChecked()
    {
        var history = new[]
        {
            new HistoryRequest(2019, "corn", 100, null),                         // before acquisition year
            new HistoryRequest(2025, "kelp", 100, null),                         // unknown crop
            new HistoryRequest(2025, "corn", null, null),                        // crop without yield
            new HistoryRequest(2025, null, 50, null),                            // yield without crop
            new HistoryRequest(2025, null, null, new Dictionary<string, decimal?> { ["N"] = -5 }), // negative applied
        };

        var errors = ReportRequestValidator.Validate(Valid(history: history, acquired: new DateOnly(2023, 1, 1)), Reference);

        Assert.True(errors.ContainsKey("history[0].year"));
        Assert.True(errors.ContainsKey("history[1].crop"));
        Assert.True(errors.ContainsKey("history[2].yieldPerAcre"));
        Assert.True(errors.ContainsKey("history[3].crop"));
        Assert.True(errors.ContainsKey("history[4].appliedPoundsPerAcre.N"));
    }
}
