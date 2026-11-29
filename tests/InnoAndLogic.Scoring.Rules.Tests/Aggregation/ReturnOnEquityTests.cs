using System.Collections.Generic;
using InnoAndLogic.Scoring.Rules.Aggregation;
using InnoAndLogic.Scoring.Rules.Input;
using InnoAndLogic.Scoring.Rules.Options;
using Xunit;
using static InnoAndLogic.Scoring.Rules.Tests.Support.TestInputs;

namespace InnoAndLogic.Scoring.Rules.Tests.Aggregation;

public class ReturnOnEquityTests {
    private static readonly AggregationRules Rules = new();

    private static BalanceSheet SheetWithEquity(string reportDate, decimal? equity) => Sheet(reportDate) with { Equity = equity };

    private static decimal? AverageEquityFor(string yearEnd, params BalanceSheet[] sheetsNewestFirst) =>
        ReturnOnEquity.AverageEquity(Date(yearEnd), sheetsNewestFirst, Rules);

    private static RoeCandidate Candidate(string yearEnd, decimal? numerator, decimal? averageEquity) =>
        new(Date(yearEnd), numerator, averageEquity);

    // --- average equity (W-3) ---

    [Fact]
    public void AverageEquity_WithAnOpeningSheet_AveragesOpeningAndClosing() {
        Assert.Equal(150m, AverageEquityFor("2025-12-31", SheetWithEquity("2025-12-31", 200m), SheetWithEquity("2024-12-31", 100m)));
    }

    [Fact]
    public void AverageEquity_WithAnOpeningExactly330DaysBefore_UsesIt() {
        Assert.Equal(150m, AverageEquityFor("2025-12-31",
            SheetWithEquity("2025-12-31", 200m), SheetWithEquity(Date("2025-12-31").AddDays(-330).ToString("yyyy-MM-dd"), 100m)));
    }

    [Fact]
    public void AverageEquity_WithAnOpeningExactly400DaysBefore_UsesIt() {
        Assert.Equal(150m, AverageEquityFor("2025-12-31",
            SheetWithEquity("2025-12-31", 200m), SheetWithEquity(Date("2025-12-31").AddDays(-400).ToString("yyyy-MM-dd"), 100m)));
    }

    [Fact]
    public void AverageEquity_WithTheFirstSheetPast330Days401DaysBefore_UsesClosingOnly() {
        Assert.Equal(200m, AverageEquityFor("2025-12-31",
            SheetWithEquity("2025-12-31", 200m), SheetWithEquity(Date("2025-12-31").AddDays(-401).ToString("yyyy-MM-dd"), 100m)));
    }

    [Fact]
    public void AverageEquity_SkipsASheet329DaysBeforeAndTakesTheNextOlderOne() {
        Assert.Equal(150m, AverageEquityFor("2025-12-31",
            SheetWithEquity("2025-12-31", 200m),
            SheetWithEquity(Date("2025-12-31").AddDays(-329).ToString("yyyy-MM-dd"), 999m),
            SheetWithEquity(Date("2025-12-31").AddDays(-365).ToString("yyyy-MM-dd"), 100m)));
    }

    [Fact]
    public void AverageEquity_WithTwoSheetsInRange_UsesTheMostRecent() {
        Assert.Equal(150m, AverageEquityFor("2025-12-31",
            SheetWithEquity("2025-12-31", 200m),
            SheetWithEquity(Date("2025-12-31").AddDays(-340).ToString("yyyy-MM-dd"), 100m),
            SheetWithEquity(Date("2025-12-31").AddDays(-390).ToString("yyyy-MM-dd"), 0m)));
    }

    [Fact]
    public void AverageEquity_WithAnOpeningSheetWithoutEquity_UsesClosingOnly() {
        Assert.Equal(200m, AverageEquityFor("2025-12-31",
            SheetWithEquity("2025-12-31", 200m), SheetWithEquity("2024-12-31", null), SheetWithEquity("2023-12-31", 100m)));
    }

    [Fact]
    public void AverageEquity_WithoutAnOpeningSheet_UsesClosingOnly() {
        Assert.Equal(200m, AverageEquityFor("2025-12-31", SheetWithEquity("2025-12-31", 200m)));
    }

    [Fact]
    public void AverageEquity_WithoutAClosingSheet_IsNull() {
        Assert.Null(AverageEquityFor("2025-12-31", SheetWithEquity("2025-09-30", 200m), SheetWithEquity("2024-12-31", 100m)));
    }

    [Fact]
    public void AverageEquity_WithAClosingSheetWithoutEquity_IsNull() {
        Assert.Null(AverageEquityFor("2025-12-31", SheetWithEquity("2025-12-31", null), SheetWithEquity("2024-12-31", 100m)));
    }

    [Fact]
    public void AverageEquity_ReadsSheetsOlderThanTheYear() {
        Assert.Equal(150m, AverageEquityFor("2024-12-31",
            SheetWithEquity("2025-12-31", 999m), SheetWithEquity("2024-12-31", 200m), SheetWithEquity("2023-12-31", 100m)));
    }

    // --- Compute ---

    [Fact]
    public void Compute_SumsTheEnteringYears() {
        List<RoeCandidate> candidates = new() {
            Candidate("2025-12-31", numerator: 30m, averageEquity: 200m),
            Candidate("2024-12-31", numerator: 10m, averageEquity: 200m),
        };

        RoeResult result = ReturnOnEquity.Compute(candidates, minYears: 2);

        Assert.Equal(10m, result.Value);
        Assert.False(result.SignFail);
        Assert.Equal(2, result.EnteringYears);
        Assert.Equal(40m, result.SumNumerator);
        Assert.Equal(400m, result.SumAverageEquity);
        Assert.Equal(2, result.Years.Count);
        Assert.Equal(new RoeYear(Date("2025-12-31"), 30m, 200m, 15m), result.Years[0]);
        Assert.Equal(new RoeYear(Date("2024-12-31"), 10m, 200m, 5m), result.Years[1]);
    }

    [Fact]
    public void Compute_LeavesOutYearsWithoutANumeratorOrAverageEquity() {
        List<RoeCandidate> candidates = new() {
            Candidate("2025-12-31", numerator: null, averageEquity: 200m),
            Candidate("2024-12-31", numerator: 10m, averageEquity: null),
            Candidate("2023-12-31", numerator: 20m, averageEquity: 100m),
            Candidate("2022-12-31", numerator: 20m, averageEquity: 100m),
        };

        RoeResult result = ReturnOnEquity.Compute(candidates, minYears: 2);

        Assert.Equal(2, result.EnteringYears);
        Assert.Equal(20m, result.Value);
        Assert.Equal(Date("2023-12-31"), result.Years[0].YearEnd);
    }

    [Fact]
    public void Compute_WithOneEnteringYear_IsNotAvailableButKeepsTheYear() {
        List<RoeCandidate> candidates = new() {
            Candidate("2025-12-31", numerator: 30m, averageEquity: -200m),
            Candidate("2024-12-31", numerator: null, averageEquity: 200m),
        };

        RoeResult result = ReturnOnEquity.Compute(candidates, minYears: 2);

        Assert.Null(result.Value);
        Assert.False(result.SignFail);
        Assert.Equal(1, result.EnteringYears);
        Assert.Single(result.Years);
    }

    [Fact]
    public void Compute_WithANegativeEquityYear_SignFailsWithAPositiveSum() {
        List<RoeCandidate> candidates = new() {
            Candidate("2025-12-31", numerator: 30m, averageEquity: 500m),
            Candidate("2024-12-31", numerator: 10m, averageEquity: -100m),
        };

        RoeResult result = ReturnOnEquity.Compute(candidates, minYears: 2);

        Assert.True(result.SignFail);
        Assert.Equal(10m, result.Value);
        Assert.Equal(6m, result.Years[0].Pct);
        Assert.Null(result.Years[1].Pct);
    }

    [Fact]
    public void Compute_WithAZeroEquityYear_SignFailsAndHasNoPct() {
        List<RoeCandidate> candidates = new() {
            Candidate("2025-12-31", numerator: 30m, averageEquity: 300m),
            Candidate("2024-12-31", numerator: 10m, averageEquity: 0m),
        };

        RoeResult result = ReturnOnEquity.Compute(candidates, minYears: 2);

        Assert.True(result.SignFail);
        Assert.Null(result.Years[1].Pct);
    }

    [Fact]
    public void Compute_WithANegativeEquitySum_SignFails() {
        List<RoeCandidate> candidates = new() {
            Candidate("2025-12-31", numerator: -30m, averageEquity: -300m),
            Candidate("2024-12-31", numerator: -10m, averageEquity: -100m),
        };

        RoeResult result = ReturnOnEquity.Compute(candidates, minYears: 2);

        Assert.True(result.SignFail);
        Assert.Equal(10m, result.Value);
    }

    [Fact]
    public void Compute_WithAnEquitySumOfZero_SignFailsWithNoValue() {
        List<RoeCandidate> candidates = new() {
            Candidate("2025-12-31", numerator: 30m, averageEquity: 100m),
            Candidate("2024-12-31", numerator: 10m, averageEquity: -100m),
        };

        RoeResult result = ReturnOnEquity.Compute(candidates, minYears: 2);

        Assert.True(result.SignFail);
        Assert.Null(result.Value);
    }

    [Fact]
    public void Compute_WithNoCandidates_IsEmpty() {
        RoeResult result = ReturnOnEquity.Compute(new List<RoeCandidate>(), minYears: 2);

        Assert.Null(result.Value);
        Assert.False(result.SignFail);
        Assert.Equal(0, result.EnteringYears);
        Assert.Empty(result.Years);
    }

    [Fact]
    public void Empty_HasNoValueAndNoYears() {
        Assert.Null(RoeResult.Empty.Value);
        Assert.False(RoeResult.Empty.SignFail);
        Assert.Equal(0, RoeResult.Empty.EnteringYears);
        Assert.Empty(RoeResult.Empty.Years);
    }

    // --- ForWindow ---

    [Fact]
    public void ForWindow_UsesNetCashFlowPlusDividendsAndOwnerEarningsAsNumerators() {
        List<AnnualYear> input = new() {
            Year("2025-12-31") with { ChangeInCash = 15m, DividendsPaid = 5m, ReportedOperatingCashFlow = 90m, CapexPurchases = 50m, PpeSales = 0m },
            Year("2024-12-31") with { ChangeInCash = 5m, DividendsPaid = 15m, ReportedOperatingCashFlow = 70m, CapexPurchases = 50m, PpeSales = 0m },
        };
        List<BalanceSheet> sheets = new() {
            SheetWithEquity("2025-12-31", 300m), SheetWithEquity("2024-12-31", 100m), SheetWithEquity("2023-12-31", 100m),
        };

        RoeResults results = ReturnOnEquity.ForWindow(WindowYear.Build(input), sheets, Rules);

        Assert.Equal(40m, results.CashFlow.SumNumerator);          // (15 + 5) + (5 + 15)
        Assert.Equal(60m, results.OwnerEarnings.SumNumerator);     // (90 − 50) + (70 − 50)
        Assert.Equal(300m, results.CashFlow.SumAverageEquity);     // 200 + 100
        Assert.Equal(300m, results.OwnerEarnings.SumAverageEquity);
        Assert.Equal(40m * 100m / 300m, results.CashFlow.Value);
    }

    [Fact]
    public void ForWindow_LeavesACashFlowYearWithoutNetCashFlowOut() {
        List<AnnualYear> input = new() {
            Year("2025-12-31") with { ChangeInCash = null, DividendsPaid = 5m },
            Year("2024-12-31"),
            Year("2023-12-31"),
        };
        List<BalanceSheet> sheets = new() { Sheet("2025-12-31"), Sheet("2024-12-31"), Sheet("2023-12-31") };

        RoeResults results = ReturnOnEquity.ForWindow(WindowYear.Build(input), sheets, Rules);

        Assert.Equal(2, results.CashFlow.EnteringYears);
        Assert.Equal(3, results.OwnerEarnings.EnteringYears);
    }
}
