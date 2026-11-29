using System.Globalization;
using InnoAndLogic.Scoring.Rules.Common;
using InnoAndLogic.Scoring.Rules.Options;
using Xunit;

namespace InnoAndLogic.Scoring.Rules.Tests.Options;

public class EvaluationRulesTests {
    [Fact]
    public void Defaults_MatchTheRules() {
        EvaluationRules rules = new();

        Assert.Equal(150_000_000m, rules.BookValueFloorUsd);
        Assert.Equal(8m, rules.MaxPriceTargetReturnPct);
        Assert.Equal(5, rules.RoeConsistencyWindowYears);
        Assert.Equal(4, rules.RoeConsistencyMinYears);
        Assert.Equal(3, rules.RoeConsistencyMinUsableYears);
        Assert.Equal(18, rules.StaleReportMonths);
        Assert.Equal(7, rules.MaxFxRateLagDays);
        Assert.Equal(8m, rules.FinancialLowerEarningsYieldPct);
    }

    [Fact]
    public void Validate_WithDefaults_Succeeds() {
        Assert.True(new EvaluationRules().Validate().IsSuccess);
    }

    public static TheoryData<EvaluationRules, string> InvalidRules() => new() {
        { new EvaluationRules { BookValueFloorUsd = -1m }, nameof(EvaluationRules.BookValueFloorUsd) },
        { new EvaluationRules { MaxPriceTargetReturnPct = 0m }, nameof(EvaluationRules.MaxPriceTargetReturnPct) },
        { new EvaluationRules { MaxPriceTargetReturnPct = 100.01m }, nameof(EvaluationRules.MaxPriceTargetReturnPct) },
        { new EvaluationRules { RoeConsistencyWindowYears = 0 }, nameof(EvaluationRules.RoeConsistencyWindowYears) },
        { new EvaluationRules { RoeConsistencyMinYears = 0 }, nameof(EvaluationRules.RoeConsistencyMinYears) },
        { new EvaluationRules { RoeConsistencyMinYears = 6 }, nameof(EvaluationRules.RoeConsistencyMinYears) },
        { new EvaluationRules { RoeConsistencyMinUsableYears = 0 }, nameof(EvaluationRules.RoeConsistencyMinUsableYears) },
        { new EvaluationRules { RoeConsistencyMinUsableYears = 6 }, nameof(EvaluationRules.RoeConsistencyMinUsableYears) },
        { new EvaluationRules { StaleReportMonths = 0 }, nameof(EvaluationRules.StaleReportMonths) },
        { new EvaluationRules { MaxFxRateLagDays = -1 }, nameof(EvaluationRules.MaxFxRateLagDays) },
        { new EvaluationRules { FinancialLowerEarningsYieldPct = 0m }, nameof(EvaluationRules.FinancialLowerEarningsYieldPct) },
        { new EvaluationRules { FinancialLowerEarningsYieldPct = 101m }, nameof(EvaluationRules.FinancialLowerEarningsYieldPct) },
    };

    [Theory]
    [MemberData(nameof(InvalidRules))]
    public void Validate_WithAnInvalidValue_FailsNamingTheSetting(EvaluationRules rules, string settingName) {
        Result result = rules.Validate();

        Assert.Equal(ErrorCodes.InvalidOptions, result.ErrorCode);
        Assert.Contains(settingName, result.ErrorMessage);
    }

    [Fact]
    public void Validate_WithBoundaryValues_Succeeds() {
        EvaluationRules rules = new() {
            BookValueFloorUsd = 0m,
            MaxPriceTargetReturnPct = 100m,
            RoeConsistencyWindowYears = 1,
            RoeConsistencyMinYears = 1,
            RoeConsistencyMinUsableYears = 1,
            StaleReportMonths = 1,
            MaxFxRateLagDays = 0,
            FinancialLowerEarningsYieldPct = 100m,
        };

        Assert.True(rules.Validate().IsSuccess);
    }

    [Fact]
    public void Validate_WithMinYearsEqualToTheWindow_Succeeds() {
        EvaluationRules rules = new() { RoeConsistencyWindowYears = 5, RoeConsistencyMinYears = 5, RoeConsistencyMinUsableYears = 5 };

        Assert.True(rules.Validate().IsSuccess);
    }

    [Fact]
    public void Validate_FormatsDecimalsWithTheInvariantCulture() {
        CultureInfo original = CultureInfo.CurrentCulture;
        try {
            CultureInfo.CurrentCulture = new CultureInfo("fr-FR");

            Result result = new EvaluationRules { MaxPriceTargetReturnPct = 100.01m }.Validate();

            Assert.Contains("(100.01)", result.ErrorMessage);
        } finally {
            CultureInfo.CurrentCulture = original;
        }
    }
}
