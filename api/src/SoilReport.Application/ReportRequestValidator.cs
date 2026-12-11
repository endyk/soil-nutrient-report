using System.Globalization;
using SoilReport.Domain;

namespace SoilReport.Application;

public static class ReportRequestValidator
{
    public const int MaxFieldNameLength = 100;
    public const int MaxSamples = 2000;
    public const decimal DefaultDepthInches = 6.75m;
    public const int DefaultAmortizationYears = 4;
    public const int MaxAmortizationYears = 30;

    /// <summary>Grid acres must add up to the field's acres within this fraction (2%).</summary>
    public const decimal GridAcresTolerance = 0.02m;

    /// <summary>Keys are the camelCase JSON paths (for example <c>samples[0].ppm.N</c>) so clients can map them to inputs.</summary>
    public static IReadOnlyDictionary<string, string[]> Validate(ReportRequest request, ReferenceData reference)
    {
        var errors = new Dictionary<string, string[]>();
        void Add(string key, string message) => errors[key] = [message];

        if (string.IsNullOrWhiteSpace(request.FieldName)) Add("fieldName", "Field name is required.");
        else if (request.FieldName.Trim().Length > MaxFieldNameLength) Add("fieldName", $"Field name must be {MaxFieldNameLength} characters or fewer.");

        var regionKnown = false;
        if (string.IsNullOrWhiteSpace(request.Region)) Add("region", "Region is required.");
        else if (!reference.HasRegion(request.Region)) Add("region", $"Unknown region '{request.Region}'. Known regions: {string.Join(", ", reference.Regions)}.");
        else regionKnown = true;

        if (request.Acres is null) Add("acres", "Acres is required.");
        else if (request.Acres <= 0) Add("acres", "Acres must be greater than zero.");

        if (request.AcquisitionDate is null) Add("acquisitionDate", "Acquisition date is required.");
        if (request.SampledOn is null) Add("sampledOn", "Sampling date is required.");
        if (request.AcquisitionDate is { } acquired && request.SampledOn is { } sampled && acquired > sampled)
            Add("acquisitionDate", "Acquisition date must not be after the sampling date.");
        if (regionKnown && request.AcquisitionDate is { } date && !errors.ContainsKey("acquisitionDate"))
            CheckPrices(reference, request.Region!, date, Add);

        if (request.AmortizationYears is < 1 or > MaxAmortizationYears)
            Add("amortizationYears", $"Amortization years must be between 1 and {MaxAmortizationYears}.");

        ValidateSamples(request, reference, errors, Add);
        ValidateHistory(request, reference, errors, Add);
        return errors;
    }

    private static void CheckPrices(ReferenceData reference, string region, DateOnly date, Action<string, string> add)
    {
        foreach (var nutrient in reference.Nutrients)
        {
            if (reference.TryGetPrice(region, nutrient.Code, date, out _, out _)) continue;
            add("acquisitionDate", $"No price in effect for region '{region}' on {date:yyyy-MM-dd}; the earliest price date is {reference.EarliestPriceDate(region):yyyy-MM-dd}.");
            return;
        }
    }

    private static void ValidateSamples(ReportRequest request, ReferenceData reference, Dictionary<string, string[]> errors, Action<string, string> add)
    {
        if (request.Samples is null || request.Samples.Count == 0)
        {
            add("samples", "At least one grid sample is required.");
            return;
        }
        if (request.Samples.Count > MaxSamples)
        {
            add("samples", $"At most {MaxSamples} grid samples are allowed.");
            return;
        }

        var gridAcresOk = true;
        for (var i = 0; i < request.Samples.Count; i++)
        {
            var s = request.Samples[i];
            var path = $"samples[{i}]";
            if (s.Latitude is null) add($"{path}.latitude", "Latitude is required.");
            else if (s.Latitude is < -90 or > 90) add($"{path}.latitude", "Latitude must be between -90 and 90.");
            if (s.Longitude is null) add($"{path}.longitude", "Longitude is required.");
            else if (s.Longitude is < -180 or > 180) add($"{path}.longitude", "Longitude must be between -180 and 180.");
            if (s.GridAcres is null or <= 0) { add($"{path}.gridAcres", "Grid acres must be greater than zero."); gridAcresOk = false; }
            if (s.DepthInches is <= 0) add($"{path}.depthInches", "Sample depth must be greater than zero.");
            CheckNutrientMap(s.Ppm, $"{path}.ppm", "ppm", reference, requireAll: true, add);
        }

        if (gridAcresOk && request.Acres is > 0)
        {
            var sum = request.Samples.Sum(s => s.GridAcres!.Value);
            if (Math.Abs(sum - request.Acres.Value) > request.Acres.Value * GridAcresTolerance)
                add("samples", string.Create(CultureInfo.InvariantCulture,
                    $"Grid acres add up to {sum}, which is not within {GridAcresTolerance:P0} of the field's {request.Acres} acres."));
        }
    }

    private static void ValidateHistory(ReportRequest request, ReferenceData reference, Dictionary<string, string[]> errors, Action<string, string> add)
    {
        if (request.History is null) return;
        var seen = new HashSet<int>();
        for (var i = 0; i < request.History.Count; i++)
        {
            var h = request.History[i];
            var path = $"history[{i}]";
            if (h.Year is null) add($"{path}.year", "Year is required.");
            else
            {
                if (request.AcquisitionDate is { } acquired && request.SampledOn is { } sampled && (h.Year < acquired.Year || h.Year > sampled.Year))
                    add($"{path}.year", $"Year must be between the acquisition year ({acquired.Year}) and the sampling year ({sampled.Year}).");
                if (!seen.Add(h.Year.Value)) add($"{path}.year", $"History year {h.Year} appears more than once.");
            }

            if (h.Crop is not null && !reference.HasCrop(h.Crop)) add($"{path}.crop", $"Unknown crop '{h.Crop}'. Known crops: {string.Join(", ", reference.Crops)}.");
            else if (h.Crop is not null && h.YieldPerAcre is null) add($"{path}.yieldPerAcre", "Yield is required when a crop is named.");
            else if (h.Crop is null && h.YieldPerAcre is not null) add($"{path}.crop", "A crop is required when a yield is given.");
            if (h.YieldPerAcre is < 0) add($"{path}.yieldPerAcre", "Yield must not be negative.");
            CheckNutrientMap(h.AppliedPoundsPerAcre, $"{path}.appliedPoundsPerAcre", "Applied pounds", reference, requireAll: false, add);
        }
    }

    private static void CheckNutrientMap(IReadOnlyDictionary<string, decimal?>? values, string path, string label, ReferenceData reference, bool requireAll, Action<string, string> add)
    {
        foreach (var nutrient in reference.Nutrients)
        {
            if (values is null || !values.TryGetValue(nutrient.Code, out var v) || v is null)
            {
                if (requireAll) add($"{path}.{nutrient.Code}", $"{label} for {nutrient.Name} ({nutrient.Code}) is required.");
            }
            else if (v < 0) add($"{path}.{nutrient.Code}", $"{label} must not be negative.");
        }
        if (values is null) return;
        foreach (var code in values.Keys.Where(k => reference.Nutrients.All(n => n.Code != k)))
            add($"{path}.{code}", $"Unknown nutrient '{code}'.");
    }
}
