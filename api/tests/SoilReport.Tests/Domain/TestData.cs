using SoilReport.Domain;

namespace SoilReport.Tests.Domain;

/// <summary>Small synthetic reference data and builders shared by the domain tests.</summary>
internal static class TestData
{
    public static readonly DateOnly D2022 = new(2022, 1, 1);
    public static readonly DateOnly D2024 = new(2024, 1, 1);

    public static Dictionary<string, decimal> ByCode(decimal n, decimal p) => new() { ["N"] = n, ["P"] = p };

    /// <summary>Two nutrients, one region with two price dates, one crop. Baselines N 50, P 20 lb/acre.</summary>
    public static ReferenceData Reference() => new(
        nutrients: [new("N", "Nitrogen"), new("P", "Phosphorus")],
        baselinePoundsPerAcreByRegion: new Dictionary<string, IReadOnlyDictionary<string, decimal>>
        {
            ["Plains"] = ByCode(50, 20),
        },
        pricesByRegion: new Dictionary<string, IReadOnlyList<PricePoint>>
        {
            ["Plains"] =
            [
                new(D2022, ByCode(1.00m, 2.00m)),
                new(D2024, ByCode(9.00m, 9.00m)),
            ],
        },
        crops: new Dictionary<string, CropRemoval>
        {
            ["corn"] = new("corn", "bu/ac", ByCode(0.5m, 0.25m)),
        });

    public static GridSample Sample(decimal gridAcres, decimal n, decimal p, decimal depth = 6m, decimal lat = 41m, decimal lon = -93m) =>
        new(lat, lon, gridAcres, depth, ByCode(n, p));

    public static FieldSurvey Survey(
        IReadOnlyList<GridSample> samples,
        decimal acres,
        DateOnly? acquired = null,
        DateOnly? sampledOn = null,
        IReadOnlyList<HistoryYear>? history = null,
        int amortizationYears = 4) =>
        new("Test field", "Plains", acres, acquired ?? new DateOnly(2025, 3, 1), sampledOn ?? new DateOnly(2025, 3, 10), amortizationYears, samples, history ?? []);
}
