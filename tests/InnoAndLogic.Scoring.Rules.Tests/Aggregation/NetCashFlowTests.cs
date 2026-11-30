using InnoAndLogic.Scoring.Rules.Aggregation;
using InnoAndLogic.Scoring.Rules.Input;
using Xunit;
using static InnoAndLogic.Scoring.Rules.Tests.Support.TestInputs;

namespace InnoAndLogic.Scoring.Rules.Tests.Aggregation;

public class NetCashFlowTests {
    [Fact]
    public void ForYear_SubtractsNetIssuanceFromTheChangeInCash() {
        AnnualYear year = Year("2025-12-31") with { ChangeInCash = 100m, NetDebtIssuance = 30m, NetCommonIssuance = -20m, NetPreferredIssuance = 5m, PpeSales = 0m };

        Assert.Equal(100m - (30m - 20m + 5m), NetCashFlow.ForYear(year, 0m));
    }

    [Fact]
    public void ForYear_WithoutAChangeInCash_IsNull() {
        Assert.Null(NetCashFlow.ForYear(Year("2025-12-31") with { ChangeInCash = null }, 0m));
    }

    [Fact]
    public void ForYear_WhenInvalidForNetCashFlow_IsNull() {
        Assert.Null(NetCashFlow.ForYear(Year("2025-12-31") with { ValidForNetCashFlow = false }, 0m));
    }

    [Fact]
    public void ForYear_WithAZeroChangeInCash_IsComputed() {
        AnnualYear year = Year("2025-12-31") with { ChangeInCash = 0m, NetDebtIssuance = 0m, NetCommonIssuance = -15m, NetPreferredIssuance = 0m, PpeSales = 0m };

        Assert.Equal(15m, NetCashFlow.ForYear(year, 0m));
    }

    private static AnnualYear Plain() =>
        Year("2025-12-31") with { ChangeInCash = 100m, NetDebtIssuance = 0m, NetCommonIssuance = 0m, NetPreferredIssuance = 0m, PpeSales = 0m };

    [Fact]
    public void ForYear_LeavesOutBusinessSaleProceeds() {
        // Q-32
        Assert.Equal(60m, NetCashFlow.ForYear(Plain() with { BusinessSaleProceeds = 40m }, 0m));
    }

    [Fact]
    public void ForYear_LeavesOutPpeSalesAboveTheWindowMedian() {
        // Q-32: 30 of the 50 sold is above the median of 20
        Assert.Equal(70m, NetCashFlow.ForYear(Plain() with { PpeSales = 50m }, 20m));
    }

    [Theory]
    [InlineData(20)]
    [InlineData(10)]
    public void ForYear_KeepsPpeSalesUpToTheMedian(int ppeSales) {
        Assert.Equal(100m, NetCashFlow.ForYear(Plain() with { PpeSales = ppeSales }, 20m));
    }

    [Fact]
    public void ForYear_LeavesOutBothTogether() {
        Assert.Equal(100m - 40m - 30m, NetCashFlow.ForYear(Plain() with { BusinessSaleProceeds = 40m, PpeSales = 50m }, 20m));
    }

    [Fact]
    public void ForYear_WithoutAChangeInCash_IsNullEvenWithSales() {
        Assert.Null(NetCashFlow.ForYear(Plain() with { ChangeInCash = null, BusinessSaleProceeds = 40m, PpeSales = 50m }, 20m));
    }

    [Fact]
    public void BusinessSaleProceeds_DefaultsToZero() {
        Assert.Equal(0m, Year("2025-12-31").BusinessSaleProceeds);
    }
}
