using SoilReport.Domain;

namespace SoilReport.Application;

/// <summary>The one use case: validate a request, price it, run the domain calculation.</summary>
public sealed class SoilReportService(INutrientPriceProvider prices)
{
    public NutrientReport Generate(ReportRequest request)
    {
        var errors = ReportRequestValidator.Validate(request);
        if (errors.Count > 0) throw new RequestValidationException(errors);

        // Validation above guarantees these are present.
        var sample = new SoilSample(
            request.FieldName!.Trim(),
            request.Acres!.Value,
            request.SampleDepthInches ?? ReportRequestValidator.DefaultSampleDepthInches,
            new Dictionary<Nutrient, decimal>
            {
                [Nutrient.Nitrogen] = request.Nitrogen!.Value,
                [Nutrient.Phosphorus] = request.Phosphorus!.Value,
                [Nutrient.Potassium] = request.Potassium!.Value,
            });

        return NutrientValueCalculator.Calculate(sample, prices.GetPricesPerPound());
    }
}
