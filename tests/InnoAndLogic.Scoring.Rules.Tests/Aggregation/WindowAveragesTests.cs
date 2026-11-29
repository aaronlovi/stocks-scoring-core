using System.Collections.Generic;
using InnoAndLogic.Scoring.Rules.Aggregation;
using InnoAndLogic.Scoring.Rules.Input;
using Xunit;
using static InnoAndLogic.Scoring.Rules.Tests.Support.TestInputs;

namespace InnoAndLogic.Scoring.Rules.Tests.Aggregation;

public class WindowAveragesTests {
    private static WindowYear Pair(string yearEnd, decimal? netCashFlow, decimal? ownerEarnings, decimal dividends) =>
        new(Year(yearEnd) with { DividendsPaid = dividends },
            new YearFigures(Date(yearEnd), netCashFlow, ownerEarnings, CapexPurchases: 10m, Capex: 10m));

    [Fact]
    public void Compute_AveragesEachFigureOverTheYearsThatHaveIt() {
        List<WindowYear> years = new() {
            Pair("2025-12-31", netCashFlow: 30m, ownerEarnings: null, dividends: 6m),
            Pair("2024-12-31", netCashFlow: null, ownerEarnings: 50m, dividends: 100m),
            Pair("2023-12-31", netCashFlow: -10m, ownerEarnings: 70m, dividends: 0m),
        };

        WindowAverages averages = WindowAverages.Compute(years);

        Assert.Equal(10m, averages.AverageNetCashFlow);
        Assert.Equal(60m, averages.AverageOwnerEarnings);
        Assert.Equal(2, averages.NetCashFlowYears);
        Assert.Equal(2, averages.OwnerEarningsYears);
    }

    [Fact]
    public void Compute_AveragesDividendsOverTheNetCashFlowYearsOnly() {
        List<WindowYear> years = new() {
            Pair("2025-12-31", netCashFlow: 30m, ownerEarnings: 1m, dividends: 6m),
            Pair("2024-12-31", netCashFlow: null, ownerEarnings: 1m, dividends: 100m),
            Pair("2023-12-31", netCashFlow: -10m, ownerEarnings: 1m, dividends: 0m),
        };

        Assert.Equal(3m, WindowAverages.Compute(years).AverageDividends);
    }

    [Fact]
    public void Compute_DoesNotRoundTheMean() {
        List<WindowYear> years = new() {
            Pair("2025-12-31", netCashFlow: 1m, ownerEarnings: 1m, dividends: 1m),
            Pair("2024-12-31", netCashFlow: 0m, ownerEarnings: 0m, dividends: 0m),
            Pair("2023-12-31", netCashFlow: 0m, ownerEarnings: 0m, dividends: 0m),
        };

        Assert.Equal(1m / 3m, WindowAverages.Compute(years).AverageNetCashFlow);
    }

    [Fact]
    public void Compute_WithoutAnyNetCashFlowYear_LeavesNetCashFlowAndDividendsNull() {
        List<WindowYear> years = new() { Pair("2025-12-31", netCashFlow: null, ownerEarnings: 5m, dividends: 6m) };

        WindowAverages averages = WindowAverages.Compute(years);

        Assert.Null(averages.AverageNetCashFlow);
        Assert.Null(averages.AverageDividends);
        Assert.Equal(0, averages.NetCashFlowYears);
        Assert.Equal(5m, averages.AverageOwnerEarnings);
    }

    [Fact]
    public void Compute_WithNoYears_IsAllNull() {
        WindowAverages averages = WindowAverages.Compute(new List<WindowYear>());

        Assert.Null(averages.AverageNetCashFlow);
        Assert.Null(averages.AverageDividends);
        Assert.Null(averages.AverageOwnerEarnings);
        Assert.Equal(0, averages.NetCashFlowYears);
        Assert.Equal(0, averages.OwnerEarningsYears);
    }
}
