using System;
using System.Collections.Generic;
using InnoAndLogic.Scoring.Rules.Aggregation;
using InnoAndLogic.Scoring.Rules.Common;
using InnoAndLogic.Scoring.Rules.Input;
using InnoAndLogic.Scoring.Rules.Options;
using Xunit;
using static InnoAndLogic.Scoring.Rules.Tests.Support.TestInputs;

namespace InnoAndLogic.Scoring.Rules.Tests.Aggregation;

public class AggregatorTests {
    private static readonly AggregationRules Rules = new();

    [Fact]
    public void Aggregate_WithAnOrdinaryCompany_FillsEveryFigure() {
        CompanyInput input = Company("2025-12-31", "2024-12-31", "2023-12-31", "2022-12-31", "2021-12-31", "2020-12-31");
        input = input with {
            LatestBalanceSheet = input.LatestBalanceSheet with { Goodwill = 100m, Intangibles = 50m },
            NewestReportDate = Date("2026-03-31"),
        };

        Result<CompanyFigures> result = Aggregator.Aggregate(input, Rules);

        Assert.True(result.IsSuccess);
        CompanyFigures figures = result.Value!;
        Assert.Equal(CompanyFigures.CurrentVersion, figures.Version);
        Assert.Equal("USD", figures.ReportingCurrency);
        Assert.Equal(FinancialGroup.None, figures.Group);
        Assert.Equal(Date("2026-03-31"), figures.NewestReportDate);
        Assert.Equal(5, figures.HistoryYears);
        Assert.Equal(Date("2025-12-31"), figures.NewestYearEnd);
        Assert.Equal(Date("2025-12-31"), figures.LatestBalanceSheetDate);
        Assert.Equal(1_000m, figures.Equity);
        Assert.Equal(100m, figures.Goodwill);
        Assert.Equal(50m, figures.Intangibles);
        Assert.Equal(850m, figures.BookValue);
        Assert.Equal(200m, figures.LongTermDebt);
        Assert.Equal(50m, figures.CurrentDebt);
        Assert.Equal(250m, figures.TotalDebt);
        Assert.Equal(20m, figures.LatestDividendsPaid);
        // each test year: NCF 10, OE 150 − (50 − min(1, median 1)) = 101
        Assert.Equal(10m, figures.AverageNetCashFlow);
        Assert.Equal(20m, figures.AverageDividends);
        Assert.Equal(101m, figures.AverageOwnerEarnings);
        Assert.Equal(101m, figures.LatestOwnerEarnings);
        Assert.Equal(10m, figures.LatestNetCashFlow);
        Assert.Equal(5, figures.NetCashFlowYears);
        Assert.Equal(5, figures.OwnerEarningsYears);
        Assert.Equal(3m, figures.RoeCashFlow.Value);            // (10 + 20) ÷ 1,000
        Assert.Equal(10.1m, figures.RoeOwnerEarnings.Value);
        Assert.Equal(5, figures.RoeOwnerEarnings.EnteringYears);
        Assert.Equal(400m + 4m * 20m, figures.AdjustedRetainedEarnings);
        Assert.Equal(400m, figures.OldestRetainedEarnings);
        Assert.False(figures.CurrentRetainedEarningsEstimated);
        Assert.False(figures.OldestRetainedEarningsEstimated);
        Assert.Equal(5, figures.Years.Count);
        Assert.Equal(Date("2021-12-31"), figures.Years[4].YearEnd);
        Assert.Equal(49m, figures.Years[0].Capex);
    }

    [Fact]
    public void Aggregate_UsesTheSixthSheetAsTheOldestYearsOpening() {
        CompanyInput input = Company("2025-12-31", "2024-12-31");
        input = input with {
            AnnualBalanceSheets = new List<BalanceSheet> {
                input.AnnualBalanceSheets[0], input.AnnualBalanceSheets[1], Sheet("2023-12-31") with { Equity = 0m },
            },
        };

        CompanyFigures figures = Aggregator.Aggregate(input, Rules).Value!;

        Assert.Equal(500m, figures.RoeOwnerEarnings.Years[1].AverageEquity);
    }

    [Fact]
    public void Aggregate_BookValue_LeavesOutTheNewestAnnualPreferred() {
        // Q-33: common equity less goodwill and intangibles
        CompanyInput input = Company("2025-12-31", "2024-12-31");
        input = input with {
            AnnualBalanceSheets = new[] { input.AnnualBalanceSheets[0] with { PreferredValue = 120m }, input.AnnualBalanceSheets[1] with { PreferredValue = 999m } },
            LatestBalanceSheet = input.LatestBalanceSheet with { Goodwill = 100m, Intangibles = 50m },
        };

        Assert.Equal(1_000m - 120m - 150m, Aggregator.Aggregate(input, Rules).Value!.BookValue);
    }

    [Fact]
    public void Aggregate_BookValue_WithoutAnnualSheets_LeavesOutNoPreferred() {
        CompanyInput input = Company("2025-12-31") with { AnnualBalanceSheets = System.Array.Empty<BalanceSheet>() };

        Assert.Equal(1_000m, Aggregator.Aggregate(input, Rules).Value!.BookValue);
    }

    [Fact]
    public void Aggregate_WithoutEquity_LeavesBookValueNull() {
        CompanyInput input = Company("2025-12-31");
        input = input with { LatestBalanceSheet = input.LatestBalanceSheet with { Equity = null } };

        Assert.Null(Aggregator.Aggregate(input, Rules).Value!.BookValue);
    }

    [Fact]
    public void Aggregate_WithNoYears_HasNoHistoryAndKeepsTheBalanceSheet() {
        CompanyFigures figures = Aggregator.Aggregate(Company(), Rules).Value!;

        Assert.Equal(0, figures.HistoryYears);
        Assert.Null(figures.NewestYearEnd);
        Assert.Null(figures.AverageOwnerEarnings);
        Assert.Null(figures.LatestOwnerEarnings);
        Assert.Null(figures.RoeOwnerEarnings.Value);
        Assert.Empty(figures.Years);
        Assert.Equal(1_000m, figures.Equity);
    }

    [Fact]
    public void Aggregate_WithInvalidInput_FailsWithInvalidInput() {
        Result<CompanyFigures> result = Aggregator.Aggregate(Company("2025-12-31") with { ReportingCurrency = "usd" }, Rules);

        Assert.Equal(ErrorCodes.InvalidInput, result.ErrorCode);
        Assert.Null(result.Value);
    }

    [Fact]
    public void Aggregate_WithInvalidRules_FailsWithInvalidOptions() {
        Result<CompanyFigures> result = Aggregator.Aggregate(Company("2025-12-31"), Rules with { WindowYears = 0 });

        Assert.Equal(ErrorCodes.InvalidOptions, result.ErrorCode);
    }

    [Fact]
    public void Aggregate_WithNullArguments_Throws() {
        Assert.Throws<ArgumentNullException>(() => Aggregator.Aggregate(null!, Rules));
        Assert.Throws<ArgumentNullException>(() => Aggregator.Aggregate(Company("2025-12-31"), null!));
    }
}
