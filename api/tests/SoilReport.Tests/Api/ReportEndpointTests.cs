using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.AspNetCore.Mvc.Testing;

namespace SoilReport.Tests.Api;

public class ReportEndpointTests(WebApplicationFactory<Program> factory) : IClassFixture<WebApplicationFactory<Program>>
{
    private readonly HttpClient _client = factory.CreateClient();

    [Fact]
    public async Task Post_ValidSample_ReturnsRowsAndTotalUsingConfiguredPrices()
    {
        var response = await _client.PostAsJsonAsync("/api/reports", new
        {
            fieldName = "North 40",
            acres = 100,
            sampleDepthInches = 6,
            nitrogen = 20,
            phosphorus = 30,
            potassium = 150,
        });

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        using var doc = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        var root = doc.RootElement;
        Assert.Equal("North 40", root.GetProperty("fieldName").GetString());

        var lines = root.GetProperty("lines").EnumerateArray().ToDictionary(l => l.GetProperty("nutrient").GetString()!);
        Assert.Equal(40m, lines["Nitrogen"].GetProperty("poundsPerAcre").GetDecimal());
        Assert.Equal(4_000m, lines["Nitrogen"].GetProperty("totalPounds").GetDecimal());
        Assert.Equal(2_400.00m, lines["Nitrogen"].GetProperty("value").GetDecimal());
        Assert.Equal(60m, lines["Phosphorus"].GetProperty("poundsPerAcre").GetDecimal());
        Assert.Equal(6_000m, lines["Phosphorus"].GetProperty("totalPounds").GetDecimal());
        Assert.Equal(4_800.00m, lines["Phosphorus"].GetProperty("value").GetDecimal());
        Assert.Equal(300m, lines["Potassium"].GetProperty("poundsPerAcre").GetDecimal());
        Assert.Equal(30_000m, lines["Potassium"].GetProperty("totalPounds").GetDecimal());
        Assert.Equal(13_500.00m, lines["Potassium"].GetProperty("value").GetDecimal());
        Assert.Equal(20_700.00m, root.GetProperty("totalValue").GetDecimal());
        Assert.Contains("Not agronomic, financial or tax advice", root.GetProperty("disclaimer").GetString());
    }

    [Fact]
    public async Task Post_RoundsMoneyToTwoDecimalsAtTheEdge()
    {
        var response = await _client.PostAsJsonAsync("/api/reports", new
        {
            fieldName = "Odd",
            acres = 0.333,
            nitrogen = 1.111,
            phosphorus = 0,
            potassium = 0,
        });

        using var doc = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        // 1.111 ppm * 2 lb/acre/ppm * 0.333 acres * 0.60 USD/lb = 0.44393... -> 0.44
        Assert.Equal(0.44m, doc.RootElement.GetProperty("totalValue").GetDecimal());
    }

    [Fact]
    public async Task Post_InvalidSample_Returns400ProblemDetailsWithFieldErrors()
    {
        var response = await _client.PostAsJsonAsync("/api/reports", new
        {
            fieldName = "North 40",
            acres = 0,
            nitrogen = -1,
            phosphorus = 30,
            potassium = 150,
        });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);
        using var doc = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        var errors = doc.RootElement.GetProperty("errors");
        Assert.True(errors.TryGetProperty("acres", out _));
        Assert.True(errors.TryGetProperty("nitrogen", out _));
        Assert.False(errors.TryGetProperty("phosphorus", out _));
    }

    [Fact]
    public async Task Post_MalformedJson_Returns400()
    {
        var response = await _client.PostAsync("/api/reports",
            new StringContent("{ not json", System.Text.Encoding.UTF8, "application/json"));

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task Health_ReturnsOk()
    {
        var response = await _client.GetAsync("/health");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    [Fact]
    public async Task OpenApiDocument_IsServed()
    {
        var response = await _client.GetAsync("/openapi/v1.json");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }
}
