namespace SoilReport.Application;

/// <summary>Raw, untrusted input. Values are nullable so a missing value is reported, not silently zeroed.</summary>
public sealed record ReportRequest(
    string? FieldName,
    string? Region,
    decimal? Acres,
    DateOnly? AcquisitionDate,
    DateOnly? SampledOn,
    int? AmortizationYears,
    IReadOnlyList<SampleRequest>? Samples,
    IReadOnlyList<HistoryRequest>? History);

public sealed record SampleRequest(
    decimal? Latitude,
    decimal? Longitude,
    decimal? GridAcres,
    decimal? DepthInches,
    IReadOnlyDictionary<string, decimal?>? Ppm);

public sealed record HistoryRequest(
    int? Year,
    string? Crop,
    decimal? YieldPerAcre,
    IReadOnlyDictionary<string, decimal?>? AppliedPoundsPerAcre);
