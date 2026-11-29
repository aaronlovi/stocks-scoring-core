using InnoAndLogic.Scoring.Rules.Common;
using InnoAndLogic.Scoring.Rules.Options;
using Xunit;

namespace InnoAndLogic.Scoring.Rules.Tests.Options;

public class AggregationRulesTests {
    [Fact]
    public void Defaults_MatchTheRules() {
        AggregationRules rules = new();

        Assert.Equal(5, rules.WindowYears);
        Assert.Equal(330, rules.OpeningMinDays);
        Assert.Equal(400, rules.OpeningMaxDays);
        Assert.Equal(460, rules.LatestYearMaxAgeDays);
        Assert.Equal(2, rules.MinRoeYears);
        Assert.Equal(3, rules.MinFinancialYears);
    }

    [Fact]
    public void Validate_WithDefaults_Succeeds() {
        Assert.True(new AggregationRules().Validate().IsSuccess);
    }

    public static TheoryData<AggregationRules, string> InvalidRules() => new() {
        { new AggregationRules { WindowYears = 0 }, nameof(AggregationRules.WindowYears) },
        { new AggregationRules { OpeningMinDays = 0 }, nameof(AggregationRules.OpeningMinDays) },
        { new AggregationRules { OpeningMaxDays = -1 }, nameof(AggregationRules.OpeningMaxDays) },
        { new AggregationRules { LatestYearMaxAgeDays = 0 }, nameof(AggregationRules.LatestYearMaxAgeDays) },
        { new AggregationRules { MinRoeYears = 0 }, nameof(AggregationRules.MinRoeYears) },
        { new AggregationRules { MinFinancialYears = -3 }, nameof(AggregationRules.MinFinancialYears) },
        { new AggregationRules { OpeningMinDays = 400, OpeningMaxDays = 400 }, nameof(AggregationRules.OpeningMinDays) },
        { new AggregationRules { OpeningMinDays = 401, OpeningMaxDays = 400 }, nameof(AggregationRules.OpeningMinDays) },
    };

    [Theory]
    [MemberData(nameof(InvalidRules))]
    public void Validate_WithAnInvalidValue_FailsNamingTheSetting(AggregationRules rules, string settingName) {
        Result result = rules.Validate();

        Assert.Equal(ErrorCodes.InvalidOptions, result.ErrorCode);
        Assert.Contains(settingName, result.ErrorMessage);
    }

    [Fact]
    public void Validate_WithSmallestValidValues_Succeeds() {
        AggregationRules rules = new() {
            WindowYears = 1, OpeningMinDays = 1, OpeningMaxDays = 2, LatestYearMaxAgeDays = 1, MinRoeYears = 1, MinFinancialYears = 1,
        };

        Assert.True(rules.Validate().IsSuccess);
    }
}
