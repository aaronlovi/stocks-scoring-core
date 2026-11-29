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
        RetainedEarningsFigures figures = RetainedEarnings.Compute(Window(), Window(), Sheets(), Latest("2025-12-31", 500m));

        Assert.Equal(400m, figures.Oldest);
        Assert.True(figures.OldestEstimated);
    }

    [Fact]
    public void Compute_AddsBackTheYearsAfterTheOldestOnly() {
        RetainedEarningsFigures figures = RetainedEarnings.Compute(Window(), Window(), Sheets(), Latest("2025-12-31", 500m));

        // 500 + (10 − (−5) − 0) + (20 − 3 − 1); the oldest year's 999s are left out
        Assert.Equal(500m + 15m + 16m, figures.Adjusted);
    }

    [Fact]
    public void Compute_LeavesOutYearsAfterTheLatestSheet() {
        RetainedEarningsFigures figures = RetainedEarnings.Compute(Window(), Window(), Sheets(), Latest("2025-06-30", 480m));

        Assert.Equal(480m + 16m, figures.Adjusted);
    }

    [Fact]
    public void Compute_CarriesTheCurrentEstimatedFlag() {
        BalanceSheet latest = Latest("2025-12-31", 500m) with { RetainedEarningsEstimated = true };

        Assert.True(RetainedEarnings.Compute(Window(), Window(), Sheets(), latest).CurrentEstimated);
    }

    [Fact]
    public void Compute_WithoutCurrentRetainedEarnings_LeavesAdjustedNullButKeepsTheOldest() {
        RetainedEarningsFigures figures = RetainedEarnings.Compute(Window(), Window(), Sheets(), Latest("2025-12-31", null));

        Assert.Null(figures.Adjusted);
        Assert.Equal(400m, figures.Oldest);
    }

    private static List<BalanceSheet> SheetsWithoutTheOldestYears() {
        List<BalanceSheet> sheets = Sheets();
        sheets.RemoveAt(2);
        return sheets;
    }

    [Fact]
    public void Compute_WithoutASheetForTheOldestYear_EstimatesBackFromTheNearestLaterSheet() {
        RetainedEarningsFigures figures = RetainedEarnings.Compute(Window(), Window(), SheetsWithoutTheOldestYears(), Latest("2025-12-31", 500m));

        // 2024's 450 less 2024's (NI 100 − dividends 20); the oldest year's own figures are left out
        Assert.Equal(450m - 80m, figures.Oldest);
        Assert.True(figures.OldestEstimated);
        Assert.Equal(531m, figures.Adjusted);
    }

    [Fact]
    public void Compute_WithoutASheetForTheOldestYear_SkipsALaterSheetWithoutTheFigure() {
        List<BalanceSheet> sheets = SheetsWithoutTheOldestYears();
        sheets[1] = sheets[1] with { RetainedEarnings = null };

        RetainedEarningsFigures figures = RetainedEarnings.Compute(Window(), Window(), sheets, Latest("2025-12-31", 500m));

        // 2025's 500 less (100 − 10) for 2025 and (100 − 20) for 2024
        Assert.Equal(500m - 90m - 80m, figures.Oldest);
        Assert.True(figures.OldestEstimated);
    }

    [Fact]
    public void Compute_WithoutASheetForTheOldestYear_CountsAYearOutsideTheWindow() {
        List<AnnualYear> window = Window();
        window.RemoveAt(1);
        List<AnnualYear> years = Window();

        RetainedEarningsFigures figures = RetainedEarnings.Compute(window, years, SheetsWithoutTheOldestYears(), Latest("2025-12-31", 500m));

        Assert.Equal(450m - 80m, figures.Oldest);
    }

    [Fact]
    public void Compute_WithoutASheetForTheOldestYear_SkipsAYearMissingFromTheInput() {
        List<BalanceSheet> sheets = SheetsWithoutTheOldestYears();
        sheets[1] = sheets[1] with { RetainedEarnings = null };
        List<AnnualYear> years = Window();
        years.RemoveAt(1);

        RetainedEarningsFigures figures = RetainedEarnings.Compute(years, years, sheets, Latest("2025-12-31", 500m));

        // no 2024 year at all: only 2025's (100 − 10) comes off, as M-18 did
        Assert.Equal(500m - 90m, figures.Oldest);
    }

    [Fact]
    public void Compute_WithoutASheetForTheOldestYear_AndANetIncomeMissingInBetween_LeavesTheOldestNull() {
        List<AnnualYear> years = Window();
        years[1] = years[1] with { NetIncome = null };

        RetainedEarningsFigures figures = RetainedEarnings.Compute(years, years, SheetsWithoutTheOldestYears(), Latest("2025-12-31", 500m));

        Assert.Null(figures.Oldest);
        Assert.False(figures.OldestEstimated);
    }

    [Fact]
    public void Compute_WithoutASheetForTheOldestYear_IgnoresAMissingNetIncomeOutsideTheRange() {
        List<AnnualYear> years = Window();
        years[0] = years[0] with { NetIncome = null };
        years[2] = years[2] with { NetIncome = null };

        RetainedEarningsFigures figures = RetainedEarnings.Compute(years, years, SheetsWithoutTheOldestYears(), Latest("2025-12-31", 500m));

        Assert.Equal(450m - 80m, figures.Oldest);
    }

    [Fact]
    public void Compute_WithoutASheetForTheOldestYear_AndNoLaterSheetWithTheFigure_LeavesTheOldestNull() {
        // the 2022 sheet (RE 1) is older than the oldest year, so it is no anchor
        List<BalanceSheet> sheets = SheetsWithoutTheOldestYears();
        sheets[0] = sheets[0] with { RetainedEarnings = null };
        sheets[1] = sheets[1] with { RetainedEarnings = null };

        RetainedEarningsFigures figures = RetainedEarnings.Compute(Window(), Window(), sheets, Latest("2025-12-31", 500m));

        Assert.Null(figures.Oldest);
        Assert.False(figures.OldestEstimated);
    }


    [Fact]
    public void Compute_WithAnOldestSheetWithoutTheFigure_LeavesTheOldestNotEstimated() {
        List<BalanceSheet> sheets = Sheets();
        sheets[2] = sheets[2] with { RetainedEarnings = null };

        RetainedEarningsFigures figures = RetainedEarnings.Compute(Window(), Window(), sheets, Latest("2025-12-31", 500m));

        Assert.Null(figures.Oldest);
        Assert.False(figures.OldestEstimated);
    }

    [Fact]
    public void Compute_WithNoWindowYears_IsTheCurrentRetainedEarnings() {
        RetainedEarningsFigures figures = RetainedEarnings.Compute(new List<AnnualYear>(), new List<AnnualYear>(), Sheets(), Latest("2025-12-31", 500m));

        Assert.Equal(500m, figures.Adjusted);
        Assert.Null(figures.Oldest);
    }
}
