using System.Net;
using System.Net.Http.Json;
using System.Text.Json;

namespace SoilReport.Tests.Api;

/// <summary>Real API + real SQL Server + the checked-in EF migrations. Needs TEST_SQL_CONNECTION.</summary>
[Trait("Category", "Integration")]
public class ReportPersistenceTests(SqlApiFactory factory) : IClassFixture<SqlApiFactory>
{
    private readonly HttpClient _client = factory.CreateClient();

    private static Dictionary<string, decimal> Ppm(decimal n, decimal p, decimal k, decimal s, decimal zn) =>
        new() { ["N"] = n, ["P"] = p, ["K"] = k, ["S"] = s, ["Zn"] = zn };

    private async Task<JsonElement> Json(HttpResponseMessage response) =>
        JsonDocument.Parse(await response.Content.ReadAsStringAsync()).RootElement.Clone();

    private async Task<JsonElement> SampleRequest() => await Json(await _client.GetAsync("/sample-fields/north-80"));

    [Fact]
    public async Task SavedReport_ReadsBackWithTheSameTotalsAsTheCalculation()
    {
        var request = await SampleRequest();
        var calculated = await Json(await _client.PostAsJsonAsync("/api/reports", request));

        var created = await _client.PostAsJsonAsync("/reports", request);
        Assert.Equal(HttpStatusCode.Created, created.StatusCode);
        var createdBody = await Json(created);
        var id = createdBody.GetProperty("id").GetGuid();
        Assert.Equal($"/reports/{id}", created.Headers.Location?.ToString());

        var fetched = await Json(await _client.GetAsync($"/reports/{id}"));

        Assert.Equal(6_470.00m, fetched.GetProperty("report").GetProperty("totalValue").GetDecimal());
        Assert.Equal(calculated.GetProperty("totalValue").GetDecimal(), fetched.GetProperty("report").GetProperty("totalValue").GetDecimal());
        // The whole report, line by line, is identical to what the calculate endpoint returns.
        Assert.Equal(calculated.GetRawText(), fetched.GetProperty("report").GetRawText());
        Assert.Equal(createdBody.GetProperty("report").GetRawText(), fetched.GetProperty("report").GetRawText());
    }

    [Fact]
    public async Task SavedReport_WithNonTerminatingDivision_StillRoundTripsAtTheEdge()
    {
        // Three unequal grid cells make the weighted average a repeating decimal (a 28-digit decimal in the domain).
        var request = new
        {
            fieldName = "Thirds", region = "Delta", acres = 30, acquisitionDate = "2025-01-10", sampledOn = "2025-01-20", amortizationYears = 3,
            samples = new[]
            {
                new { latitude = 33.1, longitude = -91.1, gridAcres = 7, depthInches = 6.75, ppm = Ppm(301, 333, 977, 11, 3.7m) },
                new { latitude = 33.2, longitude = -91.2, gridAcres = 11, depthInches = 6.0, ppm = Ppm(233, 411, 1203, 13, 4.1m) },
                new { latitude = 33.3, longitude = -91.3, gridAcres = 12, depthInches = 9.0, ppm = Ppm(277, 389, 1011, 17, 5.3m) },
            },
        };
        var calculated = await Json(await _client.PostAsJsonAsync("/api/reports", request));

        var id = (await Json(await _client.PostAsJsonAsync("/reports", request))).GetProperty("id").GetGuid();
        var fetched = await Json(await _client.GetAsync($"/reports/{id}"));

        Assert.True(calculated.GetProperty("totalValue").GetDecimal() > 0);
        Assert.Equal(calculated.GetRawText(), fetched.GetProperty("report").GetRawText());
    }

    [Fact]
    public async Task List_ReturnsNewestFirst()
    {
        var request = await SampleRequest();
        await _client.PostAsJsonAsync("/reports", request);
        var newest = (await Json(await _client.PostAsJsonAsync("/reports", request))).GetProperty("id").GetGuid();

        var list = (await Json(await _client.GetAsync("/reports"))).EnumerateArray().ToList();

        Assert.Equal(newest, list[0].GetProperty("id").GetGuid());
        Assert.Equal(6_470.00m, list[0].GetProperty("totalValue").GetDecimal());
        Assert.Equal("North 80", list[0].GetProperty("fieldName").GetString());
        Assert.True(list.Count <= 20);
    }

    [Fact]
    public async Task Get_UnknownId_Returns404() =>
        Assert.Equal(HttpStatusCode.NotFound, (await _client.GetAsync($"/reports/{Guid.NewGuid()}")).StatusCode);

    [Fact]
    public async Task Save_InvalidRequest_Returns400_AndStoresNothing()
    {
        var before = (await Json(await _client.GetAsync("/reports"))).GetArrayLength();

        var response = await _client.PostAsJsonAsync("/reports", new { fieldName = "" });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal(before, (await Json(await _client.GetAsync("/reports"))).GetArrayLength());
    }
}
