using SoilReport.Application;
using SoilReport.Domain;
using SoilReport.Tests.Domain;

namespace SoilReport.Tests.Application;

public class SoilReportServiceTests
{
    private sealed class FakeReference : IReferenceDataProvider
    {
        public ReferenceData Get() => TestData.Reference();
    }

    private sealed class FakeRepository : IReportRepository
    {
        public List<SavedReport> Saved { get; } = [];

        public Task<SavedReport> SaveAsync(NutrientReport report, CancellationToken cancellationToken)
        {
            var saved = new SavedReport(Guid.NewGuid(), DateTimeOffset.UnixEpoch, report);
            Saved.Add(saved);
            return Task.FromResult(saved);
        }

        public Task<SavedReport?> GetAsync(Guid id, CancellationToken cancellationToken) => Task.FromResult(Saved.FirstOrDefault(s => s.Id == id));

        public Task<IReadOnlyList<SavedReportSummary>> ListLatestAsync(int count, CancellationToken cancellationToken) =>
            Task.FromResult<IReadOnlyList<SavedReportSummary>>(Saved.Select(s => new SavedReportSummary(s.Id, s.CreatedAt, s.Report.FieldName, s.Report.Region, s.Report.TotalValue)).ToList());
    }

    private static ReportRequest Request(string? name = " Field ") => new(
        name, "Plains", 10, new DateOnly(2025, 3, 1), new DateOnly(2025, 3, 10), null,
        [new SampleRequest(41, -93, 10, null, new Dictionary<string, decimal?> { ["N"] = 40, ["P"] = 5 })], null);

    private readonly FakeRepository _repository = new();

    private SoilReportService Service() => new(new FakeReference(), _repository);

    [Fact]
    public void Generate_AppliesDefaults_TrimsTheName_AndCalculates()
    {
        var report = Service().Generate(Request());

        Assert.Equal("Field", report.FieldName);
        Assert.Equal(4, report.AmortizationYears);                                    // default
        Assert.Equal(90m, report.Lines.Single(l => l.Nutrient == "N").CurrentPoundsPerAcre); // default depth 6.75: 40 * 2.25
    }

    [Fact]
    public void Generate_InvalidRequest_ThrowsWithFieldErrors()
    {
        var ex = Assert.Throws<RequestValidationException>(() => Service().Generate(Request(name: " ")));

        Assert.True(ex.Errors.ContainsKey("fieldName"));
    }

    [Fact]
    public async Task Save_PersistsExactlyWhatGenerateReturns()
    {
        var saved = await Service().SaveAsync(Request(), CancellationToken.None);

        var generated = Service().Generate(Request());

        Assert.Equal(generated.TotalValue, saved.Report.TotalValue);
        Assert.Equal(generated.Lines.Select(l => l.Value), saved.Report.Lines.Select(l => l.Value));
        Assert.Single(_repository.Saved);
    }

    [Fact]
    public async Task Save_InvalidRequest_PersistsNothing()
    {
        await Assert.ThrowsAsync<RequestValidationException>(() => Service().SaveAsync(Request(name: null), CancellationToken.None));

        Assert.Empty(_repository.Saved);
    }
}
