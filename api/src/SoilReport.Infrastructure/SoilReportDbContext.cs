using Microsoft.EntityFrameworkCore;

namespace SoilReport.Infrastructure;

public sealed class SoilReportDbContext(DbContextOptions<SoilReportDbContext> options) : DbContext(options)
{
    /// <summary>Quantities (lb, lb/acre) and money use the same wide scale so a stored report reads back exactly as computed.</summary>
    public const int QuantityPrecision = 28;
    public const int QuantityScale = 10;

    public DbSet<FieldEntity> Fields => Set<FieldEntity>();
    public DbSet<ReportEntity> Reports => Set<ReportEntity>();
    public DbSet<ReportLineEntity> ReportLines => Set<ReportLineEntity>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<FieldEntity>(f =>
        {
            f.ToTable("Field");
            f.HasKey(x => x.Id);
            f.Property(x => x.Name).HasMaxLength(100).IsRequired();
            f.Property(x => x.Region).HasMaxLength(100).IsRequired();
            f.HasIndex(x => new { x.Name, x.Region }).IsUnique();
        });

        modelBuilder.Entity<ReportEntity>(r =>
        {
            r.ToTable("Report");
            r.HasKey(x => x.Id);
            r.Property(x => x.Acres).HasPrecision(18, 4);
            r.Property(x => x.CreatedAt);
            r.HasOne(x => x.Field).WithMany(f => f.Reports).HasForeignKey(x => x.FieldId).OnDelete(DeleteBehavior.Restrict);
            r.HasMany(x => x.Lines).WithOne().HasForeignKey(l => l.ReportId).OnDelete(DeleteBehavior.Cascade);
            r.HasIndex(x => x.CreatedAt).IsDescending().HasDatabaseName("IX_Report_CreatedAt");
        });

        modelBuilder.Entity<ReportLineEntity>(l =>
        {
            l.ToTable("ReportLine");
            l.HasKey(x => new { x.ReportId, x.NutrientCode });
            l.Property(x => x.NutrientCode).HasMaxLength(16);
            l.Property(x => x.NutrientName).HasMaxLength(100).IsRequired();
            foreach (var property in new[]
            {
                nameof(ReportLineEntity.CurrentPoundsPerAcre), nameof(ReportLineEntity.AdjustmentPoundsPerAcre),
                nameof(ReportLineEntity.PoundsPerAcreAtAcquisition), nameof(ReportLineEntity.BaselinePoundsPerAcre),
                nameof(ReportLineEntity.ExcessPoundsPerAcre), nameof(ReportLineEntity.ExcessTotalPounds), nameof(ReportLineEntity.Value),
            })
                l.Property(property).HasPrecision(QuantityPrecision, QuantityScale);
            l.Property(x => x.PricePerPound).HasPrecision(18, 4);
        });
    }
}
