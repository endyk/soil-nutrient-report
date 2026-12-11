using SoilReport.Application;

namespace SoilReport.Tests.Application;

public class ReportRequestValidatorTests
{
    private static ReportRequest Valid() => new("North 40", 100m, 6m, 20m, 30m, 150m);

    [Fact]
    public void ValidRequest_HasNoErrors()
    {
        Assert.Empty(ReportRequestValidator.Validate(Valid()));
    }

    [Fact]
    public void MissingDepth_DefaultsToSixInches_NoError()
    {
        Assert.Empty(ReportRequestValidator.Validate(Valid() with { SampleDepthInches = null }));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-5)]
    public void NonPositiveAcres_IsReportedOnAcres(double acres)
    {
        var errors = ReportRequestValidator.Validate(Valid() with { Acres = (decimal)acres });

        Assert.Contains("acres", errors.Keys);
    }

    [Fact]
    public void MissingAcres_IsReported()
    {
        Assert.Contains("acres", ReportRequestValidator.Validate(Valid() with { Acres = null }).Keys);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void BlankFieldName_IsReported(string? name)
    {
        Assert.Contains("fieldName", ReportRequestValidator.Validate(Valid() with { FieldName = name }).Keys);
    }

    [Fact]
    public void OverlongFieldName_IsReported()
    {
        Assert.Contains("fieldName", ReportRequestValidator.Validate(Valid() with { FieldName = new string('x', 101) }).Keys);
    }

    [Fact]
    public void NonPositiveDepth_IsReported()
    {
        Assert.Contains("sampleDepthInches", ReportRequestValidator.Validate(Valid() with { SampleDepthInches = 0 }).Keys);
    }

    [Fact]
    public void NegativePpm_IsReportedPerNutrient()
    {
        var errors = ReportRequestValidator.Validate(Valid() with { Nitrogen = -1, Potassium = -2 });

        Assert.Contains("nitrogen", errors.Keys);
        Assert.Contains("potassium", errors.Keys);
        Assert.DoesNotContain("phosphorus", errors.Keys);
    }

    [Fact]
    public void MissingPpm_IsReported()
    {
        Assert.Contains("phosphorus", ReportRequestValidator.Validate(Valid() with { Phosphorus = null }).Keys);
    }

    [Fact]
    public void MultipleProblems_AreAllReportedTogether()
    {
        var errors = ReportRequestValidator.Validate(Valid() with { Acres = 0, Nitrogen = -1 });

        Assert.Equal(2, errors.Count);
    }
}
