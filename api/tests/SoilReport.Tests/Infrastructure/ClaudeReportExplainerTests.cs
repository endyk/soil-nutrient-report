using System.Text.Json;
using Anthropic.Models.Messages;
using SoilReport.Infrastructure;

namespace SoilReport.Tests.Infrastructure;

/// <summary>Response handling only; the live model call is covered by the Category=Live test.</summary>
public class ClaudeReportExplainerTests
{
    private static Message Response(string stopReason, string contentJson) =>
        Message.FromRawUnchecked(JsonSerializer.Deserialize<Dictionary<string, JsonElement>>($$"""
            {
              "id": "msg_test", "type": "message", "role": "assistant", "model": "claude-haiku-5-5",
              "content": {{contentJson}},
              "stop_reason": "{{stopReason}}", "stop_sequence": null,
              "usage": { "input_tokens": 10, "output_tokens": 10 }
            }
            """)!);

    [Fact]
    public void TextResponse_BecomesTheSummaryWithTheModelThatWroteIt()
    {
        var explanation = ClaudeReportExplainer.ToExplanation(Response("end_turn", """[{ "type": "text", "text": "  The total is $6,470.  " }]"""));

        Assert.Equal("The total is $6,470.", explanation.Summary);
        Assert.Equal("claude-haiku-5-5", explanation.Model);
    }

    [Fact]
    public void Refusal_Throws()
    {
        var ex = Assert.Throws<InvalidOperationException>(() =>
            ClaudeReportExplainer.ToExplanation(Response("refusal", """[{ "type": "text", "text": "I can't help with that." }]""")));

        Assert.Contains("refused", ex.Message);
    }

    [Fact]
    public void ResponseWithoutATextBlock_Throws()
    {
        var ex = Assert.Throws<InvalidOperationException>(() => ClaudeReportExplainer.ToExplanation(Response("end_turn", "[]")));

        Assert.Contains("no text block", ex.Message);
    }

    [Fact]
    public void BlankText_Throws()
    {
        Assert.Throws<InvalidOperationException>(() =>
            ClaudeReportExplainer.ToExplanation(Response("end_turn", """[{ "type": "text", "text": "   " }]""")));
    }
}
