using System.Collections.Generic;
using InnoAndLogic.Scoring.Rules.Adapters;
using InnoAndLogic.Scoring.Rules.Input;
using InnoAndLogic.Scoring.Rules.Options;
using Xunit;
using static InnoAndLogic.Scoring.Rules.Tests.Support.TestInputs;

namespace InnoAndLogic.Scoring.Rules.Tests.Adapters;

public class OpeningSheetsTests {
    private static readonly AggregationRules Rules = new();

    [Theory]
    [InlineData("2024-12-31", "2024-12-31")] // 365 days
    [InlineData("2025-02-04", "2025-02-04")] // 330 days, the minimum
    [InlineData("2024-11-26", "2024-11-26")] // 400 days, the maximum
    public void Find_TakesTheNewestSheetAtLeastTheMinimumBefore(string sheetDate, string expected) {
        List<BalanceSheet> sheets = new() { Sheet("2025-12-31"), Sheet(sheetDate), Sheet("2023-12-31") };

        Assert.Equal(Date(expected), OpeningSheets.Find(Date("2025-12-31"), sheets, Rules)!.ReportDate);
    }

    [Fact]
    public void Find_PassesOverASheetUnderTheMinimum() {
        List<BalanceSheet> sheets = new() { Sheet("2025-12-31"), Sheet("2025-02-05"), Sheet("2024-12-31") };

        Assert.Equal(Date("2024-12-31"), OpeningSheets.Find(Date("2025-12-31"), sheets, Rules)!.ReportDate);
    }

    [Fact]
    public void Find_WhenTheNewestCandidateIsPastTheMaximum_IsNullRatherThanAnOlderSheet() {
        List<BalanceSheet> sheets = new() { Sheet("2025-12-31"), Sheet("2024-11-25"), Sheet("2023-12-31") };

        Assert.Null(OpeningSheets.Find(Date("2025-12-31"), sheets, Rules));
    }

    [Fact]
    public void Find_ReturnsASheetWithoutEquity_ForTheCallerToJudge() {
        List<BalanceSheet> sheets = new() { Sheet("2025-12-31"), Sheet("2024-12-31") with { Equity = null } };

        Assert.Null(OpeningSheets.Find(Date("2025-12-31"), sheets, Rules)!.Equity);
    }

    [Fact]
    public void Find_UsesTheRulesDays() {
        List<BalanceSheet> sheets = new() { Sheet("2025-12-31"), Sheet("2024-12-31") };
        AggregationRules tight = new() { OpeningMinDays = 366, OpeningMaxDays = 400 };

        Assert.Null(OpeningSheets.Find(Date("2025-12-31"), sheets, tight));
    }

    [Fact]
    public void Find_WithNoSheets_IsNull() {
        Assert.Null(OpeningSheets.Find(Date("2025-12-31"), new List<BalanceSheet>(), Rules));
    }

    [Fact]
    public void FindIndex_IsThePositionOfTheSheetFindReturns() {
        List<BalanceSheet> sheets = new() { Sheet("2025-12-31"), Sheet("2025-02-05"), Sheet("2024-12-31"), Sheet("2023-12-31") };

        Assert.Equal(2, OpeningSheets.FindIndex(Date("2025-12-31"), sheets, Rules));
    }

    [Fact]
    public void FindIndex_WithoutAnOpening_IsMinusOne() {
        List<BalanceSheet> sheets = new() { Sheet("2025-12-31"), Sheet("2024-11-25") };

        Assert.Equal(-1, OpeningSheets.FindIndex(Date("2025-12-31"), sheets, Rules));
    }
}
