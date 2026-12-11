namespace SoilReport.Application;

public static class ReportRequestValidator
{
    public const int MaxFieldNameLength = 100;
    public const decimal DefaultSampleDepthInches = 6m;

    /// <summary>Keys are the camelCase JSON property names so the web form can map them to inputs.</summary>
    public static IReadOnlyDictionary<string, string[]> Validate(ReportRequest request)
    {
        var errors = new Dictionary<string, string[]>();

        if (string.IsNullOrWhiteSpace(request.FieldName))
            errors["fieldName"] = ["Field name is required."];
        else if (request.FieldName.Trim().Length > MaxFieldNameLength)
            errors["fieldName"] = [$"Field name must be {MaxFieldNameLength} characters or fewer."];

        if (request.Acres is null)
            errors["acres"] = ["Acres is required."];
        else if (request.Acres <= 0)
            errors["acres"] = ["Acres must be greater than zero."];

        if (request.SampleDepthInches is <= 0)
            errors["sampleDepthInches"] = ["Sample depth must be greater than zero."];

        CheckPpm(errors, "nitrogen", request.Nitrogen);
        CheckPpm(errors, "phosphorus", request.Phosphorus);
        CheckPpm(errors, "potassium", request.Potassium);

        return errors;
    }

    private static void CheckPpm(Dictionary<string, string[]> errors, string key, decimal? ppm)
    {
        if (ppm is null) errors[key] = ["A ppm value is required."];
        else if (ppm < 0) errors[key] = ["ppm must not be negative."];
    }
}
