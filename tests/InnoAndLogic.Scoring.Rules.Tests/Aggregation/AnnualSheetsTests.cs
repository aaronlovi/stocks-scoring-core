using System.Collections.Generic;
using InnoAndLogic.Scoring.Rules.Aggregation;
using InnoAndLogic.Scoring.Rules.Input;
using InnoAndLogic.Scoring.Rules.Options;
using Xunit;
using static InnoAndLogic.Scoring.Rules.Tests.Support.TestInputs;

namespace InnoAndLogic.Scoring.Rules.Tests.Aggregation;

public class AnnualSheetsTests {
    private static readonly AggregationRules Rules = new();

    private static readonly List<BalanceSheet> Sheets = new() { Sheet("2025-12-31"), Sheet("2024-12-31"), Sheet("2023-06-30") };

    [Fact]
    public void Closing_IsTheSheetDatedOnTheYearEnd() {
        Assert.Same(Sheets[1], AnnualSheets.Closing(Date("2024-12-31"), Sheets));
    }

    [Fact]
    public void Closing_WithoutASheetOnTheYearEnd_IsNull() {
        Assert.Null(AnnualSheets.Closing(Date("2024-09-30"), Sheets));
    }

    [Fact]
    public void Opening_IsTheNewestSheetInRange() {
        Assert.Same(Sheets[1], AnnualSheets.Opening(Date("2025-12-31"), Sheets, Rules));
    }

    [Fact]
    public void Opening_WhenTheFirstSheetPastTheMinimumIsTooOld_IsNull() {
        Assert.Null(AnnualSheets.Opening(Date("2024-12-31"), Sheets, Rules)); // 2023-06-30 is 550 days before
    }

    [Fact]
    public void Opening_KeepsASheetWithoutEquity() {
        List<BalanceSheet> sheets = new() { Sheet("2025-12-31"), Sheet("2024-12-31") with { Equity = null } };

        Assert.Same(sheets[1], AnnualSheets.Opening(Date("2025-12-31"), sheets, Rules));
    }
}
