using SoilReport.Domain;

namespace SoilReport.Application;

/// <summary>The use cases: validate a request, run the domain calculation, optionally persist, read back.</summary>
public sealed class SoilReportService(IReferenceDataProvider referenceData, IReportRepository repository)
{
    public const int RecentReportCount = 20;

    public NutrientReport Generate(ReportRequest request)
    {
        var reference = referenceData.Get();
        var errors = ReportRequestValidator.Validate(request, reference);
        if (errors.Count > 0) throw new RequestValidationException(errors);

        // Validation above guarantees every value used below is present.
        var survey = new FieldSurvey(
            request.FieldName!.Trim(),
            request.Region!,
            request.Acres!.Value,
            request.AcquisitionDate!.Value,
            request.SampledOn!.Value,
            request.AmortizationYears ?? ReportRequestValidator.DefaultAmortizationYears,
            request.Samples!.Select(s => new GridSample(
                s.Latitude!.Value, s.Longitude!.Value, s.GridAcres!.Value,
                s.DepthInches ?? ReportRequestValidator.DefaultDepthInches,
                s.Ppm!.ToDictionary(p => p.Key, p => p.Value!.Value))).ToList(),
            (request.History ?? []).Select(h => new HistoryYear(
                h.Year!.Value, h.Crop, h.YieldPerAcre,
                (h.AppliedPoundsPerAcre ?? new Dictionary<string, decimal?>())
                    .Where(p => p.Value is not null).ToDictionary(p => p.Key, p => p.Value!.Value))).ToList());

        return NutrientValueCalculator.Calculate(survey, reference);
    }

    public Task<SavedReport> SaveAsync(ReportRequest request, CancellationToken cancellationToken) =>
        repository.SaveAsync(Generate(request), cancellationToken);

    public Task<SavedReport?> GetAsync(Guid id, CancellationToken cancellationToken) => repository.GetAsync(id, cancellationToken);

    public Task<IReadOnlyList<SavedReportSummary>> ListRecentAsync(CancellationToken cancellationToken) =>
        repository.ListLatestAsync(RecentReportCount, cancellationToken);
}
