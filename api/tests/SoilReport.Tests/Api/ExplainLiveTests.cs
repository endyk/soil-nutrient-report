using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using SoilReport.Application;

namespace SoilReport.Tests.Api;

/// <summary>
/// Calls the real model, so it needs ANTHROPIC_API_KEY and costs a little. Excluded from CI and from the default run:
/// <c>dotnet test --filter "Category!=Live"</c> is the default; run this one with <c>--filter "Category=Live"</c>.
/// </summary>
[Trait("Category", "Live")]
public class ExplainLiveTests
{
    [Fact]
    public async Task North80_RealModelSummaryPassesTheNumberCheck()
    {
        var key = Environment.GetEnvironmentVariable("ANTHROPIC_API_KEY");
        if (string.IsNullOrWhiteSpace(key))
            throw new InvalidOperationException("ANTHROPIC_API_KEY is not set. This live test calls the real model; exclude it with --filter \"Category!=Live\".");

        using var factory = new CalculateOnlyFactory().WithWebHostBuilder(b => b.UseSetting("Anthropic:ApiKey", key));
        var client = factory.CreateClient();
        var sample = await client.GetStringAsync("/sample-fields/north-80");

        var response = await client.PostAsync("/api/reports/explain", new StringContent(sample, System.Text.Encoding.UTF8, "application/json"));

        var body = await response.Content.ReadAsStringAsync();
        Assert.True(response.StatusCode == HttpStatusCode.OK, $"Expected 200 but got {(int)response.StatusCode}: {body}");
        var root = JsonDocument.Parse(body).RootElement;
        var summary = root.GetProperty("summary").GetString()!;
        Console.WriteLine($"[{root.GetProperty("model").GetString()}] {summary}");
        Assert.Empty(SummaryNumberCheck.FindUnsupportedNumbers(summary, root.GetProperty("report").GetRawText()));
    }
}
