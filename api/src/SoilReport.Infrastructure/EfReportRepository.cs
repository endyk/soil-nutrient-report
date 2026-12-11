using Microsoft.EntityFrameworkCore;
using SoilReport.Application;
using SoilReport.Domain;

namespace SoilReport.Infrastructure;

public sealed class EfReportRepository(SoilReportDbContext db, TimeProvider clock) : IReportRepository
{
    public async Task<SavedReport> SaveAsync(NutrientReport report, CancellationToken cancellationToken)
    {
        var field = await db.Fields.SingleOrDefaultAsync(f => f.Name == report.FieldName && f.Region == report.Region, cancellationToken)
            ?? new FieldEntity { Id = Guid.NewGuid(), Name = report.FieldName, Region = report.Region };

        var entity = new ReportEntity
        {
            Id = Guid.NewGuid(),
            Field = field,
            CreatedAt = clock.GetUtcNow(),
            Acres = report.Acres,
            AcquisitionDate = report.AcquisitionDate,
            SampledOn = report.SampledOn,
            HistoryMissing = report.HistoryMissing,
            AmortizationYears = report.AmortizationYears,
            Lines = report.Lines.Select((l, position) => ToEntity(l, position)).ToList(),
        };
        db.Reports.Add(entity);
        await db.SaveChangesAsync(cancellationToken);

        return ToSaved(entity, field);
    }

    public async Task<SavedReport?> GetAsync(Guid id, CancellationToken cancellationToken)
    {
        var entity = await db.Reports.AsNoTracking().Include(r => r.Field).Include(r => r.Lines).SingleOrDefaultAsync(r => r.Id == id, cancellationToken);
        return entity is null ? null : ToSaved(entity, entity.Field);
    }

    public async Task<IReadOnlyList<SavedReportSummary>> ListLatestAsync(int count, CancellationToken cancellationToken)
    {
        var rows = await db.Reports.AsNoTracking()
            .OrderByDescending(r => r.CreatedAt)
            .Take(count)
            .Select(r => new { r.Id, r.CreatedAt, r.Field.Name, r.Field.Region, Total = r.Lines.Sum(l => l.Value) })
            .ToListAsync(cancellationToken);
        return rows.Select(r => new SavedReportSummary(r.Id, r.CreatedAt, r.Name, r.Region, r.Total)).ToList();
    }

    private static ReportLineEntity ToEntity(NutrientLine l, int position) => new()
    {
        NutrientCode = l.Nutrient,
        Position = position,
        NutrientName = l.Name,
        CurrentPoundsPerAcre = Scale(l.CurrentPoundsPerAcre),
        AdjustmentPoundsPerAcre = Scale(l.AdjustmentPoundsPerAcre),
        PoundsPerAcreAtAcquisition = Scale(l.PoundsPerAcreAtAcquisition),
        BaselinePoundsPerAcre = Scale(l.BaselinePoundsPerAcre),
        ExcessPoundsPerAcre = Scale(l.ExcessPoundsPerAcre),
        ExcessTotalPounds = Scale(l.ExcessTotalPounds),
        PricePerPound = l.PricePerPound,
        PriceEffectiveDate = l.PriceEffectiveDate,
        Value = Scale(l.Value),
    };

    /// <summary>Rounds to the column scale ourselves rather than leaving it to the driver.</summary>
    private static decimal Scale(decimal value) => Math.Round(value, SoilReportDbContext.QuantityScale, MidpointRounding.AwayFromZero);

    private static SavedReport ToSaved(ReportEntity r, FieldEntity field) => new(
        r.Id,
        r.CreatedAt,
        new NutrientReport(
            field.Name, field.Region, r.Acres, r.AcquisitionDate, r.SampledOn, r.HistoryMissing, r.AmortizationYears,
            r.Lines.OrderBy(l => l.Position).Select(l => new NutrientLine(
                l.NutrientCode, l.NutrientName, l.CurrentPoundsPerAcre, l.AdjustmentPoundsPerAcre, l.PoundsPerAcreAtAcquisition,
                l.BaselinePoundsPerAcre, l.ExcessPoundsPerAcre, l.ExcessTotalPounds, l.PricePerPound, l.PriceEffectiveDate, l.Value)).ToList()));
}
