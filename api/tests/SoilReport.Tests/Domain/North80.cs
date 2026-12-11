using SoilReport.Api.Infrastructure;
using SoilReport.Domain;

namespace SoilReport.Tests.Domain;

/// <summary>The seeded field, written out by hand (not read from the sample JSON) so the two can be compared.</summary>
internal static class North80
{
    public static ReferenceData Reference() =>
        new JsonFileReferenceDataProvider(Path.Combine(AppContext.BaseDirectory, "reference-data.json")).Get();

    private static GridSample Cell(decimal n, decimal p, decimal k, decimal s, decimal zn) => new(41.5m, -93.6m, 10m, 6.75m,
        new Dictionary<string, decimal> { ["N"] = n, ["P"] = p, ["K"] = k, ["S"] = s, ["Zn"] = zn });

    private static Dictionary<string, decimal> Applied(decimal n, decimal p, decimal k, decimal s, decimal zn) =>
        new() { ["N"] = n, ["P"] = p, ["K"] = k, ["S"] = s, ["Zn"] = zn };

    public static FieldSurvey Survey() => new(
        "North 80", "Central Plains", 80m, new DateOnly(2023, 4, 1), new DateOnly(2025, 3, 10), 4,
        [
            Cell(28, 32, 120, 8, 1.2m), Cell(30, 36, 140, 10, 1.6m), Cell(30, 38, 150, 10, 1.8m), Cell(32, 40, 160, 12, 2.0m),
            Cell(32, 40, 160, 12, 2.0m), Cell(34, 42, 170, 14, 2.2m), Cell(34, 44, 180, 14, 2.4m), Cell(36, 48, 200, 16, 2.8m),
        ],
        [
            new HistoryYear(2023, "corn", 200m, Applied(180, 60, 40, 12, 0.5m)),
            new HistoryYear(2024, "soybeans", 60m, Applied(0, 40, 60, 10, 0m)),
        ]);
}
