using SoilReport.Domain;

namespace SoilReport.Application;

public sealed record SavedReport(Guid Id, DateTimeOffset CreatedAt, NutrientReport Report);

public sealed record SavedReportSummary(Guid Id, DateTimeOffset CreatedAt, string FieldName, string Region, decimal TotalValue);

/// <summary>Persistence port. Implemented in the Infrastructure project; Application knows nothing about EF.</summary>
public interface IReportRepository
{
    Task<SavedReport> SaveAsync(NutrientReport report, CancellationToken cancellationToken);

    /// <summary>Returns null when no report has that id.</summary>
    Task<SavedReport?> GetAsync(Guid id, CancellationToken cancellationToken);

    Task<IReadOnlyList<SavedReportSummary>> ListLatestAsync(int count, CancellationToken cancellationToken);
}
