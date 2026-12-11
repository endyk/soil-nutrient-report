namespace SoilReport.Infrastructure;

/// <summary>A field is identified by name and region. Reports are snapshots hanging off it.</summary>
public sealed class FieldEntity
{
    public Guid Id { get; set; }
    public required string Name { get; set; }
    public required string Region { get; set; }
    public List<ReportEntity> Reports { get; set; } = [];
}

/// <summary>
/// One saved calculation. Field size and dates are copied here because they are facts about the report, not the field
/// (the same field can be re-reported after a boundary change). The total is not stored: it is the sum of the lines.
/// </summary>
public sealed class ReportEntity
{
    public Guid Id { get; set; }
    public Guid FieldId { get; set; }
    public FieldEntity Field { get; set; } = null!;
    public DateTimeOffset CreatedAt { get; set; }
    public decimal Acres { get; set; }
    public DateOnly AcquisitionDate { get; set; }
    public DateOnly SampledOn { get; set; }
    public bool HistoryMissing { get; set; }
    public int AmortizationYears { get; set; }
    public List<ReportLineEntity> Lines { get; set; } = [];
}

/// <summary>One row per nutrient. <see cref="Position"/> keeps the reference-data order.</summary>
public sealed class ReportLineEntity
{
    public Guid ReportId { get; set; }
    public required string NutrientCode { get; set; }
    public int Position { get; set; }
    public required string NutrientName { get; set; }
    public decimal CurrentPoundsPerAcre { get; set; }
    public decimal AdjustmentPoundsPerAcre { get; set; }
    public decimal PoundsPerAcreAtAcquisition { get; set; }
    public decimal BaselinePoundsPerAcre { get; set; }
    public decimal ExcessPoundsPerAcre { get; set; }
    public decimal ExcessTotalPounds { get; set; }
    public decimal PricePerPound { get; set; }
    public DateOnly PriceEffectiveDate { get; set; }
    public decimal Value { get; set; }
}
