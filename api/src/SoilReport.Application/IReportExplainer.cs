namespace SoilReport.Application;

/// <summary>What an explainer wrote and which model wrote it.</summary>
public sealed record ReportExplanation(string Summary, string Model);

/// <summary>
/// Port for the plain-English explanation of a calculated report. The input is the report exactly as the API returns it
/// (JSON), so the explainer and <see cref="SummaryNumberCheck"/> see the same figures the user sees.
/// </summary>
public interface IReportExplainer
{
    Task<ReportExplanation> ExplainAsync(string reportJson, CancellationToken cancellationToken);
}

/// <summary>No AI key is configured. The rest of the app runs without one; only the explanation is unavailable.</summary>
public sealed class ExplainerNotConfiguredException()
    : Exception("AI summary is not configured: set ANTHROPIC_API_KEY");

/// <summary>The summary stated a number that is not in the report.</summary>
public sealed class SummaryNumberCheckException(string number)
    : Exception($"summary failed number check: {number}")
{
    public string Number { get; } = number;
}
