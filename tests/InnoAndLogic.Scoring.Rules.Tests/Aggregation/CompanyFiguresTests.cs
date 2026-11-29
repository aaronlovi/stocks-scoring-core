using System.Text.Json;
using InnoAndLogic.Scoring.Rules.Aggregation;
using InnoAndLogic.Scoring.Rules.Common;
using InnoAndLogic.Scoring.Rules.Options;
using Xunit;
using static InnoAndLogic.Scoring.Rules.Tests.Support.TestInputs;

namespace InnoAndLogic.Scoring.Rules.Tests.Aggregation;

public class CompanyFiguresTests {
    private static readonly JsonSerializerOptions CamelCase = new(JsonSerializerDefaults.Web);

    [Fact]
    public void Defaults_AreTheCurrentVersionWithEmptyRoeAndNoYears() {
        CompanyFigures figures = new();

        Assert.Equal(1, figures.Version);
        Assert.Equal("", figures.ReportingCurrency);
        Assert.Same(RoeResult.Empty, figures.RoeCashFlow);
        Assert.Same(RoeResult.Empty, figures.RoeOwnerEarnings);
        Assert.Empty(figures.Years);
    }

    [Fact]
    public void CompanyFigures_RoundTripsThroughCamelCaseJson() {
        CompanyFigures figures = Aggregator.Aggregate(Company("2025-12-31", "2024-12-31", "2023-12-31"), new AggregationRules()).Value!;

        string json = JsonSerializer.Serialize(figures, CamelCase);
        CompanyFigures? restored = JsonSerializer.Deserialize<CompanyFigures>(json, CamelCase);

        Assert.Contains("\"roeOwnerEarnings\":", json);
        Assert.Contains("\"latestBalanceSheetDate\":\"2025-12-31\"", json);
        Assert.NotNull(restored);
        Assert.Equal(json, JsonSerializer.Serialize(restored, CamelCase));
    }

    [Fact]
    public void CompanyFigures_SerializesTheGroupByName() {
        CompanyFigures figures = Aggregator.Aggregate(Bank("2025-12-31", "2024-12-31"), new AggregationRules()).Value!;

        string json = JsonSerializer.Serialize(figures, CamelCase);

        Assert.Contains("\"group\":\"Bank\"", json);
        Assert.Equal(FinancialGroup.Bank, JsonSerializer.Deserialize<CompanyFigures>(json, CamelCase)!.Group);
    }

    [Fact]
    public void CompanyFigures_WithFinancialFigures_RoundTripsThroughCamelCaseJson() {
        CompanyFigures figures = Aggregator.Aggregate(Bank("2025-12-31", "2024-12-31", "2023-12-31", "2022-12-31"), new AggregationRules()).Value!;

        string json = JsonSerializer.Serialize(figures, CamelCase);
        CompanyFigures? restored = JsonSerializer.Deserialize<CompanyFigures>(json, CamelCase);

        Assert.Contains("\"financial\":{", json);
        Assert.Contains("\"roeEconomic\":", json);
        Assert.Equal(json, JsonSerializer.Serialize(restored, CamelCase));
    }
}
