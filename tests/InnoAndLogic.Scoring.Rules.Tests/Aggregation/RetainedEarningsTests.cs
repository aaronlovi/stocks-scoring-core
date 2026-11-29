using System.Collections.Generic;
using InnoAndLogic.Scoring.Rules.Aggregation;
using InnoAndLogic.Scoring.Rules.Input;
using Xunit;
using static InnoAndLogic.Scoring.Rules.Tests.Support.TestInputs;

namespace InnoAndLogic.Scoring.Rules.Tests.Aggregation;

public class RetainedEarningsTests {
    private static List<AnnualYear> Window() => new() {
        Year("2025-12-31") with { DividendsPaid = 10m, NetCommonIssuance = -5m, NetPreferredIssuance = 0m },
        Year("2024-12-31") with { DividendsPaid = 20m, NetCommonIssuance = 3m, NetPreferredIssuance = 1m },
        Year("2023-12-31") with { DividendsPaid = 999m, NetCommonIssuance = 999m, NetPreferredIssuance = 999m },
    };

    private static List<BalanceSheet> Sheets() => new() {
        Sheet("2025-12-31") with { RetainedEarnings = 500m },
        Sheet("2024-12-31") with { RetainedEarnings = 450m },
        Sheet("2023-12-31") with { RetainedEarnings = 400m, RetainedEarningsEstimated = true },
        Sheet("2022-12-31") with { RetainedEarnings = 1m },
    };

    private static BalanceSheet Latest(string reportDate, decimal? retainedEarnings) =>
        Sheet(reportDate) with { RetainedEarnings = retainedEarnings };

    [Fact]
    public void Compute_TakesTheOldestFromTheOldestWindowYearsClosingSheet() {
        RetainedEarningsFigures figures = RetainedEarnings.Compute(Window(), Sheets(), Latest("2025-12-31", 500m));

        Assert.Equal(400m, figures.Oldest);
        Assert.True(figures.OldestEstimated);
    }

    [Fact]
    public void Compute_AddsBackTheYearsAfterTheOldestOnly() {
        RetainedEarningsFigures figures = RetainedEarnings.Compute(Window(), Sheets(), Latest("2025-12-31", 500m));

        // 500 + (10 − (−5) − 0) + (20 − 3 − 1); the oldest year's 999s are left out
        Assert.Equal(500m + 15m + 16m, figures.Adjusted);
    }

    [Fact]
    public void Compute_LeavesOutYearsAfterTheLatestSheet() {
        RetainedEarningsFigures figures = RetainedEarnings.Compute(Window(), Sheets(), Latest("2025-06-30", 480m));

        Assert.Equal(480m + 16m, figures.Adjusted);
    }

    [Fact]
    public void Compute_CarriesTheCurrentEstimatedFlag() {
        BalanceSheet latest = Latest("2025-12-31", 500m) with { RetainedEarningsEstimated = true };

        Assert.True(RetainedEarnings.Compute(Window(), Sheets(), latest).CurrentEstimated);
    }

    [Fact]
    public void Compute_WithoutCurrentRetainedEarnings_LeavesAdjustedNullButKeepsTheOldest() {
        RetainedEarningsFigures figures = RetainedEarnings.Compute(Window(), Sheets(), Latest("2025-12-31", null));

        Assert.Null(figures.Adjusted);
        Assert.Equal(400m, figures.Oldest);
    }

    [Fact]
    public void Compute_WithoutASheetForTheOldestYear_LeavesTheOldestNullButKeepsAdjusted() {
        List<BalanceSheet> sheets = Sheets();
        sheets.RemoveAt(2);

        RetainedEarningsFigures figures = RetainedEarnings.Compute(Window(), sheets, Latest("2025-12-31", 500m));

        Assert.Null(figures.Oldest);
        Assert.False(figures.OldestEstimated);
        Assert.Equal(531m, figures.Adjusted);
    }

    [Fact]
    public void Compute_WithAnOldestSheetWithoutTheFigure_LeavesTheOldestNotEstimated() {
        List<BalanceSheet> sheets = Sheets();
        sheets[2] = sheets[2] with { RetainedEarnings = null };

        RetainedEarningsFigures figures = RetainedEarnings.Compute(Window(), sheets, Latest("2025-12-31", 500m));

        Assert.Null(figures.Oldest);
        Assert.False(figures.OldestEstimated);
    }

    [Fact]
    public void Compute_WithNoWindowYears_IsTheCurrentRetainedEarnings() {
        RetainedEarningsFigures figures = RetainedEarnings.Compute(new List<AnnualYear>(), Sheets(), Latest("2025-12-31", 500m));

        Assert.Equal(500m, figures.Adjusted);
        Assert.Null(figures.Oldest);
    }
}
