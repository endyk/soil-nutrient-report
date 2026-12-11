using SoilReport.Application;

namespace SoilReport.Api.Infrastructure;

/// <summary>Registered when no Anthropic key is configured, so the app starts and only the explanation fails, loudly.</summary>
public sealed class UnconfiguredReportExplainer : IReportExplainer
{
    public Task<ReportExplanation> ExplainAsync(string reportJson, CancellationToken cancellationToken) =>
        throw new ExplainerNotConfiguredException();
}
