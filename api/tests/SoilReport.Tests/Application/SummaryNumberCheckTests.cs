using SoilReport.Application;

namespace SoilReport.Tests.Application;

public class SummaryNumberCheckTests
{
    // A trimmed report in the shape the API returns (rounded as shown: money to cents, pounds to 4 places).
    private const string ReportJson = """
        {
          "fieldName": "North 80", "region": "Central Plains", "acres": 80,
          "acquisitionDate": "2022-01-01", "sampledOn": "2026-03-15", "historyMissing": false,
          "lines": [
            { "nutrient": "N", "excessPoundsPerAcre": 0, "value": 0, "note": "no excess over baseline" },
            { "nutrient": "P", "excessPoundsPerAcre": 28, "excessTotalPounds": 2240, "pricePerPound": 0.85, "value": 1904.00 },
            { "nutrient": "K", "excessPoundsPerAcre": 94, "value": 4512.00 }
          ],
          "totalValue": 6470.00,
          "warnings": [],
          "amortization": { "years": 4, "schedule": [ { "year": 1, "amount": 1617.50, "remaining": 4852.50 } ] }
        }
        """;

    [Fact]
    public void FaithfulSummary_HasNoUnsupportedNumbers()
    {
        const string summary = "North 80 holds an estimated $6,470 of nutrient value across its 80 acres. " +
            "Phosphorus accounts for $1,904.00 (28 lb per acre over baseline, 2,240 lb in total) and potassium for $4,512. " +
            "Nitrogen is zero because there is no excess over baseline. Spread over 4 years that is $1,617.50 a year, using 2022 prices.";

        Assert.Empty(SummaryNumberCheck.FindUnsupportedNumbers(summary, ReportJson));
    }

    [Fact]
    public void InventedNumber_IsReportedByName()
    {
        const string summary = "The field is worth $6,470, and phosphorus alone is worth $2,100.";

        var unsupported = SummaryNumberCheck.FindUnsupportedNumbers(summary, ReportJson);

        Assert.Equal(["2,100"], unsupported);
    }

    [Fact]
    public void RoundingNotShownInTheReport_IsRejected()
    {
        // The report shows 6470.00; a rounded-up "$6,500" or "$6,470.4" is a different number.
        Assert.Equal(["6,500"], SummaryNumberCheck.FindUnsupportedNumbers("Worth about $6,500 in total.", ReportJson));
        Assert.Equal(["6,470.4"], SummaryNumberCheck.FindUnsupportedNumbers("Worth $6,470.4 in total.", ReportJson));
    }

    [Fact]
    public void FormattingOnly_DoesNotChangeTheValue()
    {
        // $4,512 vs 4512.00, 4,852.5 vs 4852.50, 0.850 vs 0.85
        const string summary = "Potassium is $4512, the remainder is $4,852.5 and the price is $0.850 per pound.";

        Assert.Empty(SummaryNumberCheck.FindUnsupportedNumbers(summary, ReportJson));
    }

    [Fact]
    public void SentenceEndingPunctuation_IsNotPartOfTheNumber()
    {
        Assert.Empty(SummaryNumberCheck.FindUnsupportedNumbers("The total is $6,470. Phosphorus is $1,904, potassium $4,512.", ReportJson));
    }

    [Fact]
    public void Percentages_AreCheckedLikeAnyOtherNumber()
    {
        Assert.Equal(["29"], SummaryNumberCheck.FindUnsupportedNumbers("Phosphorus is 29% of the total.", ReportJson));
    }

    [Fact]
    public void DatesInTheReport_SupportTheirYear()
    {
        Assert.Empty(SummaryNumberCheck.FindUnsupportedNumbers("Prices are from 2022 and the field was sampled in 2026.", ReportJson));
        Assert.Equal(["2019"], SummaryNumberCheck.FindUnsupportedNumbers("Prices are from 2019.", ReportJson));
    }

    [Fact]
    public void NutrientSymbolsWithDigits_AreNotNumbers()
    {
        Assert.Empty(SummaryNumberCheck.FindUnsupportedNumbers("Phosphate (P2O5) and potash (K2O) are the main values.", ReportJson));
    }

    [Fact]
    public void RepeatedInventedNumber_IsReportedOnce()
    {
        Assert.Equal(["777"], SummaryNumberCheck.FindUnsupportedNumbers("777 lb here and 777 lb there.", ReportJson));
    }

    [Fact]
    public void ReportThatIsNotJson_Throws()
    {
        Assert.ThrowsAny<Exception>(() => SummaryNumberCheck.FindUnsupportedNumbers("Anything 1.", "not json"));
    }

    [Fact]
    public void NumbersThatAppearOnlyInUserSuppliedStrings_AreNotSupported()
    {
        // A field named "Field 999999" must not make 999999 a number the summary may state.
        const string report = """
            { "fieldName": "Field 999999", "region": "Zone 7", "acres": 80, "totalValue": 6470.00,
              "lines": [ { "nutrient": "N", "note": "see item 42", "value": 0 } ] }
            """;

        Assert.Equal(["999999"], SummaryNumberCheck.FindUnsupportedNumbers("Field 999999 is worth $6,470.", report));
        Assert.Equal(["7"], SummaryNumberCheck.FindUnsupportedNumbers("Zone 7 is worth $6,470.", report));
        Assert.Equal(["42"], SummaryNumberCheck.FindUnsupportedNumbers("Item 42 is worth $6,470.", report));
    }

    [Fact]
    public void ComputedDates_StillSupportTheirParts()
    {
        const string report = """{ "acquisitionDate": "2022-03-09", "fieldName": "Plain" }""";

        Assert.Empty(SummaryNumberCheck.FindUnsupportedNumbers("Acquired on day 9 of month 3 in 2022.", report));
    }
}
