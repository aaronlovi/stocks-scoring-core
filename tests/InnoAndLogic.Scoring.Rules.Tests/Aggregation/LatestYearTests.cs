using System;
using System.Collections.Generic;
using InnoAndLogic.Scoring.Rules.Aggregation;
using InnoAndLogic.Scoring.Rules.Input;
using Xunit;
using static InnoAndLogic.Scoring.Rules.Tests.Support.TestInputs;

namespace InnoAndLogic.Scoring.Rules.Tests.Aggregation;

public class LatestYearTests {
    private const int MaxAgeDays = 460;

    private static LatestYearFigures ComputeFor(List<AnnualYear> years, DateOnly? newestReportDate) =>
        LatestYear.Compute(years, WindowYear.Build(Window.Select(years, windowYears: 5)), newestReportDate, MaxAgeDays);

    private static List<AnnualYear> TwoYears() => new() {
        Year("2025-12-31") with { ReportedOperatingCashFlow = 150m, CapexPurchases = 50m, PpeSales = 0m, ChangeInCash = 10m, DividendsPaid = 7m },
        Year("2024-12-31") with { ReportedOperatingCashFlow = 999m, ChangeInCash = 999m, DividendsPaid = 99m },
    };

    [Fact]
    public void Compute_TakesTheNewestYearsFigures() {
        LatestYearFigures latest = ComputeFor(TwoYears(), Date("2026-03-31"));

        Assert.Equal(100m, latest.LatestOwnerEarnings);
        Assert.Equal(10m, latest.LatestNetCashFlow);
        Assert.Equal(7m, latest.LatestDividendsPaid);
        Assert.Equal(Date("2025-12-31"), latest.NewestYearEnd);
    }

    [Fact]
    public void Compute_WithTheNewestReport460DaysAfterTheYearEnd_KeepsTheFigures() {
        LatestYearFigures latest = ComputeFor(TwoYears(), Date("2025-12-31").AddDays(460));

        Assert.NotNull(latest.LatestOwnerEarnings);
        Assert.NotNull(latest.LatestNetCashFlow);
    }

    [Fact]
    public void Compute_WithTheNewestReport461DaysAfterTheYearEnd_LeavesBothNull() {
        LatestYearFigures latest = ComputeFor(TwoYears(), Date("2025-12-31").AddDays(461));

        Assert.Null(latest.LatestOwnerEarnings);
        Assert.Null(latest.LatestNetCashFlow);
        Assert.Equal(7m, latest.LatestDividendsPaid);
        Assert.Equal(Date("2025-12-31"), latest.NewestYearEnd);
    }

    [Fact]
    public void Compute_WithoutANewestReportDate_KeepsTheFigures() {
        Assert.NotNull(ComputeFor(TwoYears(), newestReportDate: null).LatestOwnerEarnings);
    }

    [Fact]
    public void Compute_WhenTheNewestYearIsInvalidForOwnerEarnings_LeavesOnlyOwnerEarningsNull() {
        List<AnnualYear> years = TwoYears();
        years[0] = years[0] with { ValidForOwnerEarnings = false };

        LatestYearFigures latest = ComputeFor(years, Date("2026-03-31"));

        Assert.Null(latest.LatestOwnerEarnings);
        Assert.Equal(10m, latest.LatestNetCashFlow);
    }

    [Fact]
    public void Compute_WhenTheNewestYearIsInvalidForBoth_LeavesBothNullWithoutSteppingBack() {
        List<AnnualYear> years = TwoYears();
        years[0] = years[0] with { ValidForOwnerEarnings = false, ValidForNetCashFlow = false };

        LatestYearFigures latest = ComputeFor(years, Date("2026-03-31"));

        Assert.Null(latest.LatestOwnerEarnings);
        Assert.Null(latest.LatestNetCashFlow);
        Assert.Equal(7m, latest.LatestDividendsPaid);
        Assert.Equal(Date("2025-12-31"), latest.NewestYearEnd);
    }

    [Fact]
    public void Compute_WithNoYears_IsAllNull() {
        LatestYearFigures latest = ComputeFor(new List<AnnualYear>(), Date("2026-03-31"));

        Assert.Null(latest.LatestOwnerEarnings);
        Assert.Null(latest.LatestNetCashFlow);
        Assert.Null(latest.LatestDividendsPaid);
        Assert.Null(latest.NewestYearEnd);
    }

    [Fact]
    public void Compute_WithTheNewestReportBeforeTheYearEnd_KeepsTheFigures() {
        Assert.NotNull(ComputeFor(TwoYears(), Date("2025-09-30")).LatestOwnerEarnings);
    }
}
