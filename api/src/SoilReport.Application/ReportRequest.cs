namespace SoilReport.Application;

/// <summary>Raw, untrusted input. Everything is nullable so a missing value is reported, not silently zeroed.</summary>
public sealed record ReportRequest(
    string? FieldName,
    decimal? Acres,
    decimal? SampleDepthInches,
    decimal? Nitrogen,
    decimal? Phosphorus,
    decimal? Potassium);
