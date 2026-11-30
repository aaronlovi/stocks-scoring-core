using System.Collections.Generic;
using InnoAndLogic.Scoring.Rules.Aggregation;
using InnoAndLogic.Scoring.Rules.Input;
using Xunit;
using static InnoAndLogic.Scoring.Rules.Tests.Support.TestInputs;

namespace InnoAndLogic.Scoring.Rules.Tests.Aggregation;

public class WindowYearTests {
    [Fact]
    public void Build_ComputesEachYearsFiguresWithTheWindowMedian() {
        List<AnnualYear> window = new() {
            Year("2025-12-31") with { CapexPurchases = 100m, PpeSales = 60m, ReportedOperatingCashFlow = 300m, ChangeInCash = 40m },
            Year("2024-12-31") with { CapexPurchases = 80m, PpeSales = 20m },
            Year("2023-12-31") with { CapexPurchases = null, PpeSales = 0m, DepreciationAndAmortization = 10m },
        };

        IReadOnlyList<WindowYear> years = WindowYear.Build(window);

        Assert.Equal(3, years.Count);
        YearFigures newest = years[0].Figures;
        Assert.Equal(Date("2025-12-31"), newest.YearEnd);
        Assert.Equal(100m, newest.CapexPurchases);
        Assert.Equal(80m, newest.Capex);              // sales 60 capped at the median 20
        Assert.Equal(220m, newest.OwnerEarnings);
        Assert.Equal(0m, newest.NetCashFlow);           // 40 less the 40 of sales above the median (Q-32)
        Assert.Same(window[0], years[0].Input);
        Assert.Equal(60m, years[1].Figures.Capex);
        Assert.Null(years[2].Figures.Capex);
        Assert.Null(years[2].Figures.CapexPurchases);
        Assert.Null(years[2].Figures.OwnerEarnings);  // unknown capex with D&A
    }

    [Fact]
    public void Build_WithNoYears_IsEmpty() {
        Assert.Empty(WindowYear.Build(new List<AnnualYear>()));
    }
}
