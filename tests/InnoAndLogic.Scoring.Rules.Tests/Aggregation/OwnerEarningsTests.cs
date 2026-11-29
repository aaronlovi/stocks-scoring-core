using System.Collections.Generic;
using InnoAndLogic.Scoring.Rules.Aggregation;
using InnoAndLogic.Scoring.Rules.Input;
using Xunit;
using static InnoAndLogic.Scoring.Rules.Tests.Support.TestInputs;

namespace InnoAndLogic.Scoring.Rules.Tests.Aggregation;

public class OwnerEarningsTests {
    private static AnnualYear YearWithSales(decimal ppeSales) => Year("2025-12-31") with { PpeSales = ppeSales };

    // --- median of PP&E sales ---

    [Fact]
    public void MedianPpeSales_IncludesZeroSaleYears() {
        List<AnnualYear> window = new() { YearWithSales(0m), YearWithSales(30m), YearWithSales(0m) };

        Assert.Equal(0m, OwnerEarnings.MedianPpeSales(window));
    }

    [Fact]
    public void MedianPpeSales_WithAnEvenCount_AveragesTheMiddleTwo() {
        List<AnnualYear> window = new() { YearWithSales(40m), YearWithSales(10m), YearWithSales(0m), YearWithSales(25m) };

        Assert.Equal(17.5m, OwnerEarnings.MedianPpeSales(window));
    }

    [Fact]
    public void MedianPpeSales_IncludesNetOfSalesYears() {
        List<AnnualYear> window = new() {
            YearWithSales(90m) with { CapexIsNetOfSales = true }, YearWithSales(80m) with { CapexIsNetOfSales = true }, YearWithSales(0m),
        };

        Assert.Equal(80m, OwnerEarnings.MedianPpeSales(window));
    }

    [Fact]
    public void MedianPpeSales_WithNoYears_IsZero() {
        Assert.Equal(0m, OwnerEarnings.MedianPpeSales(new List<AnnualYear>()));
    }

    // --- capex per year (W-4) ---

    [Fact]
    public void Capex_WithSalesBelowTheMedian_NetsTheSales() {
        AnnualYear year = Year("2025-12-31") with { CapexPurchases = 100m, PpeSales = 10m };

        Assert.Equal(90m, OwnerEarnings.Capex(year, medianPpeSales: 20m));
    }

    [Fact]
    public void Capex_WithSalesAboveTheMedian_CapsTheSalesAtTheMedian() {
        AnnualYear year = Year("2025-12-31") with { CapexPurchases = 100m, PpeSales = 70m };

        Assert.Equal(80m, OwnerEarnings.Capex(year, medianPpeSales: 20m));
    }

    [Fact]
    public void Capex_WhenNettedSalesExceedPurchases_IsZero() {
        AnnualYear year = Year("2025-12-31") with { CapexPurchases = 10m, PpeSales = 50m };

        Assert.Equal(0m, OwnerEarnings.Capex(year, medianPpeSales: 50m));
    }

    [Fact]
    public void Capex_WhenNetOfSales_IsNotNettedAgain() {
        AnnualYear year = Year("2025-12-31") with { CapexPurchases = 100m, PpeSales = 10m, CapexIsNetOfSales = true };

        Assert.Equal(100m, OwnerEarnings.Capex(year, medianPpeSales: 20m));
    }

    [Fact]
    public void Capex_WhenNetOfSalesIsANetInflow_IsZero() {
        AnnualYear year = Year("2025-12-31") with { CapexPurchases = -30m, CapexIsNetOfSales = true };

        Assert.Equal(0m, OwnerEarnings.Capex(year, medianPpeSales: 0m));
    }

    [Fact]
    public void Capex_WithNoPurchasesFigure_IsUnknown() {
        AnnualYear year = Year("2025-12-31") with { CapexPurchases = null, PpeSales = 40m };

        Assert.Null(OwnerEarnings.Capex(year, medianPpeSales: 40m));
    }

    // --- owner earnings per year ---

    [Fact]
    public void ForYear_WithReportedOperatingCashFlow_SubtractsCapexFromIt() {
        AnnualYear year = Year("2025-12-31") with { ReportedOperatingCashFlow = 150m, NetIncome = 999m };

        Assert.Equal(110m, OwnerEarnings.ForYear(year, capex: 40m));
    }

    [Fact]
    public void ForYear_WithoutOperatingCashFlow_RebuildsFromNetIncome() {
        AnnualYear year = Year("2025-12-31") with {
            ReportedOperatingCashFlow = null, NetIncome = 100m, DepreciationAndAmortization = 30m, Depletion = 5m,
            DeferredTax = 4m, OtherNonCash = -2m, WorkingCapitalChange = -7m,
        };

        Assert.Equal(100m + 30m + 5m + 4m - 2m - 7m - 40m, OwnerEarnings.ForYear(year, capex: 40m));
    }

    [Fact]
    public void ForYear_WithNeitherOperatingCashFlowNorNetIncome_IsNull() {
        AnnualYear year = Year("2025-12-31") with { ReportedOperatingCashFlow = null, NetIncome = null };

        Assert.Null(OwnerEarnings.ForYear(year, capex: 40m));
    }

    [Fact]
    public void ForYear_WhenInvalidForOwnerEarnings_IsNull() {
        AnnualYear year = Year("2025-12-31") with { ValidForOwnerEarnings = false };

        Assert.Null(OwnerEarnings.ForYear(year, capex: 40m));
    }

    [Fact]
    public void ForYear_WithUnknownCapexAndPositiveDepreciation_IsNull() {
        AnnualYear year = Year("2025-12-31") with { DepreciationAndAmortization = 1m, Depletion = 0m };

        Assert.Null(OwnerEarnings.ForYear(year, capex: null));
    }

    [Fact]
    public void ForYear_WithUnknownCapexAndOnlyDepletion_IsNull() {
        AnnualYear year = Year("2025-12-31") with { DepreciationAndAmortization = 0m, Depletion = 3m };

        Assert.Null(OwnerEarnings.ForYear(year, capex: null));
    }

    [Fact]
    public void ForYear_WithUnknownCapexAndNoDepreciation_TakesCapexAsZero() {
        AnnualYear year = Year("2025-12-31") with { ReportedOperatingCashFlow = 150m, DepreciationAndAmortization = 0m, Depletion = 0m };

        Assert.Equal(150m, OwnerEarnings.ForYear(year, capex: null));
    }

    [Fact]
    public void ForYear_WithUnknownCapexAndDepreciationNettingToZero_TakesCapexAsZero() {
        AnnualYear year = Year("2025-12-31") with { ReportedOperatingCashFlow = 150m, DepreciationAndAmortization = -2m, Depletion = 2m };

        Assert.Equal(150m, OwnerEarnings.ForYear(year, capex: null));
    }

    [Fact]
    public void ForYear_CanBeNegative() {
        AnnualYear year = Year("2025-12-31") with { ReportedOperatingCashFlow = 10m };

        Assert.Equal(-30m, OwnerEarnings.ForYear(year, capex: 40m));
    }
}
