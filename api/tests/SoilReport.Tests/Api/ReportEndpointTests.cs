using System.Net;
using System.Net.Http.Json;
using System.Text.Json;

namespace SoilReport.Tests.Api;

public class ReportEndpointTests(CalculateOnlyFactory factory) : IClassFixture<CalculateOnlyFactory>
{
    private readonly HttpClient _client = factory.CreateClient();

    private static Dictionary<string, decimal> Ppm(decimal n, decimal p, decimal k, decimal s, decimal zn) =>
        new() { ["N"] = n, ["P"] = p, ["K"] = k, ["S"] = s, ["Zn"] = zn };

    private async Task<JsonElement> SampleRequest()
    {
        var response = await _client.GetAsync("/sample-fields/north-80");
        response.EnsureSuccessStatusCode();
        return JsonDocument.Parse(await response.Content.ReadAsStringAsync()).RootElement.Clone();
    }

    [Fact]
    public async Task Post_North80Sample_ReturnsTheHandComputedReport()
    {
        var response = await _client.PostAsJsonAsync("/api/reports", await SampleRequest());

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var root = JsonDocument.Parse(await response.Content.ReadAsStringAsync()).RootElement;
        var lines = root.GetProperty("lines").EnumerateArray().ToDictionary(l => l.GetProperty("nutrient").GetString()!);

        Assert.Equal(["N", "P", "K", "S", "Zn"], lines.Keys);
        Assert.Equal(108m, lines["P"].GetProperty("poundsPerAcreAtAcquisition").GetDecimal());
        Assert.Equal(18m, lines["P"].GetProperty("adjustmentPoundsPerAcre").GetDecimal());
        Assert.Equal(2_240m, lines["P"].GetProperty("excessTotalPounds").GetDecimal());
        Assert.Equal(0.85m, lines["P"].GetProperty("pricePerPound").GetDecimal());
        Assert.Equal("2022-01-01", lines["P"].GetProperty("priceEffectiveDate").GetString());
        Assert.Equal(1_904.00m, lines["P"].GetProperty("value").GetDecimal());
        Assert.Equal(4_512.00m, lines["K"].GetProperty("value").GetDecimal());
        Assert.Equal(54.00m, lines["Zn"].GetProperty("value").GetDecimal());
        Assert.Equal(0m, lines["N"].GetProperty("value").GetDecimal());
        Assert.Equal("no excess over baseline", lines["N"].GetProperty("note").GetString());
        Assert.Equal("no excess over baseline", lines["S"].GetProperty("note").GetString());
        Assert.Equal(6_470.00m, root.GetProperty("totalValue").GetDecimal());
        Assert.False(root.GetProperty("historyMissing").GetBoolean());
        Assert.Empty(root.GetProperty("warnings").EnumerateArray());
        Assert.Equal(4, root.GetProperty("amortization").GetProperty("years").GetInt32());
        var schedule = root.GetProperty("amortization").GetProperty("schedule").EnumerateArray().ToList();
        Assert.Equal([1_617.50m, 1_617.50m, 1_617.50m, 1_617.50m], schedule.Select(e => e.GetProperty("amount").GetDecimal()));
        Assert.Equal(0m, schedule[^1].GetProperty("remaining").GetDecimal());
        Assert.Contains("Not agronomic, financial or tax advice", root.GetProperty("disclaimer").GetString());
    }

    [Fact]
    public async Task Post_RoundsMoneyToCentsAtTheEdge()
    {
        // N: 1000 ppm * 2 = 2000 lb/ac, baseline 250 -> 1750 * 0.333 ac = 582.75 lb * $0.70 (2022 price) = $407.925 -> $407.93
        var response = await _client.PostAsJsonAsync("/api/reports", new
        {
            fieldName = "Odd", region = "Central Plains", acres = 0.333, acquisitionDate = "2023-01-10", sampledOn = "2023-01-20",
            samples = new[] { new { latitude = 41, longitude = -93, gridAcres = 0.333, depthInches = 6, ppm = Ppm(1000, 0, 0, 0, 0) } },
        });

        var root = JsonDocument.Parse(await response.Content.ReadAsStringAsync()).RootElement;
        Assert.Equal(407.93m, root.GetProperty("totalValue").GetDecimal());
    }

    [Fact]
    public async Task Post_NoHistoryAndOlderAcquisition_FlagsHistoryMissingInsteadOfFailing()
    {
        var response = await _client.PostAsJsonAsync("/api/reports", new
        {
            fieldName = "Old", region = "Central Plains", acres = 10, acquisitionDate = "2022-06-01", sampledOn = "2025-01-20",
            samples = new[] { new { latitude = 41, longitude = -93, gridAcres = 10, ppm = Ppm(1, 1, 1, 1, 1) } },
        });

        Assert.True(response.StatusCode == HttpStatusCode.OK, await response.Content.ReadAsStringAsync());
        var root = JsonDocument.Parse(await response.Content.ReadAsStringAsync()).RootElement;
        Assert.True(root.GetProperty("historyMissing").GetBoolean());
        Assert.Equal("history missing: estimate assumes no change", root.GetProperty("warnings")[0].GetString());
    }

    [Fact]
    public async Task Post_InvalidRequest_Returns400ProblemDetailsWithFieldErrors()
    {
        var response = await _client.PostAsJsonAsync("/api/reports", new
        {
            fieldName = "Bad", region = "Central Plains", acres = 10, acquisitionDate = "2020-01-01", sampledOn = "2025-01-20",
            samples = new[] { new { latitude = 95, longitude = -93, gridAcres = 10, ppm = Ppm(-1, 1, 1, 1, 1) } },
        });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);
        var errors = JsonDocument.Parse(await response.Content.ReadAsStringAsync()).RootElement.GetProperty("errors");
        Assert.True(errors.TryGetProperty("acquisitionDate", out _));           // no price in effect that early
        Assert.True(errors.TryGetProperty("samples[0].latitude", out _));
        Assert.True(errors.TryGetProperty("samples[0].ppm.N", out _));
        Assert.False(errors.TryGetProperty("samples[0].ppm.P", out _));
    }

    [Fact]
    public async Task Post_MalformedJson_Returns400()
    {
        var response = await _client.PostAsync("/api/reports", new StringContent("{ not json", System.Text.Encoding.UTF8, "application/json"));

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task SampleField_UnknownName_Returns404() =>
        Assert.Equal(HttpStatusCode.NotFound, (await _client.GetAsync("/sample-fields/nope")).StatusCode);

    [Fact]
    public async Task ReferenceOptions_ListsNutrientsRegionsAndCropsFromConfig()
    {
        var root = JsonDocument.Parse(await _client.GetStringAsync("/reference-options")).RootElement;

        Assert.Equal(["N", "P", "K", "S", "Zn"], root.GetProperty("nutrients").EnumerateArray().Select(n => n.GetProperty("code").GetString()));
        Assert.Equal("Zinc", root.GetProperty("nutrients")[4].GetProperty("name").GetString());
        Assert.Contains("Central Plains", root.GetProperty("regions").EnumerateArray().Select(r => r.GetString()));
        Assert.Contains("soybeans", root.GetProperty("crops").EnumerateArray().Select(c => c.GetString()));
    }

    [Fact]
    public async Task Health_ReturnsOk() => Assert.Equal(HttpStatusCode.OK, (await _client.GetAsync("/health")).StatusCode);

    [Fact]
    public async Task OpenApiDocument_IsServed() => Assert.Equal(HttpStatusCode.OK, (await _client.GetAsync("/openapi/v1.json")).StatusCode);
}
