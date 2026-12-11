using SoilReport.Domain;

namespace SoilReport.Application;

public interface IReferenceDataProvider
{
    /// <summary>The validated reference data. Implementations throw if it is unavailable or incomplete.</summary>
    ReferenceData Get();
}
