using System.Reflection;
using Anthropic;
using Anthropic.Models.Messages;
using SoilReport.Application;

namespace SoilReport.Infrastructure;

/// <summary>
/// Explains a calculated report with Claude. The model only writes prose around figures the calculator already produced;
/// <see cref="SummaryNumberCheck"/> verifies that afterwards. The system prompt is a checked-in file, not an inline string.
/// </summary>
public sealed class ClaudeReportExplainer(IAnthropicClient client) : IReportExplainer
{
    public const string ModelId = "claude-haiku-5-5";
    private const string PromptResource = "SoilReport.Infrastructure.report-explainer-system-prompt.md";

    private static readonly Lazy<string> SystemPrompt = new(LoadSystemPrompt);

    public async Task<ReportExplanation> ExplainAsync(string reportJson, CancellationToken cancellationToken)
    {
        var response = await client.Messages.Create(new MessageCreateParams
        {
            Model = ModelId,
            MaxTokens = 1024,
            System = SystemPrompt.Value,
            OutputConfig = new OutputConfig { Effort = Effort.Low },
            Messages = [new UserMessageParam { Content = reportJson }],
        }, cancellationToken);

        return ToExplanation(response);
    }

    /// <summary>A refusal or a response without text is an error, never an empty summary.</summary>
    public static ReportExplanation ToExplanation(Message response)
    {
        if (response.StopReason == "refusal")
            throw new InvalidOperationException($"The model refused to explain the report: {response.StopDetails?.Explanation ?? "no explanation given"}.");

        var text = response.Content.Select(block => block.Value).OfType<TextBlock>().FirstOrDefault()
            ?? throw new InvalidOperationException("The model response contained no text block.");
        if (string.IsNullOrWhiteSpace(text.Text))
            throw new InvalidOperationException("The model response text was empty.");

        return new ReportExplanation(text.Text.Trim(), response.Model);
    }

    private static string LoadSystemPrompt()
    {
        using var stream = typeof(ClaudeReportExplainer).Assembly.GetManifestResourceStream(PromptResource)
            ?? throw new InvalidOperationException($"Embedded resource '{PromptResource}' is missing.");
        using var reader = new StreamReader(stream);
        return reader.ReadToEnd();
    }
}
