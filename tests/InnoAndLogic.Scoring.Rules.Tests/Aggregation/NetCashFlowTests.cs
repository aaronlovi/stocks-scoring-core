using InnoAndLogic.Scoring.Rules.Aggregation;
using InnoAndLogic.Scoring.Rules.Input;
using Xunit;
using static InnoAndLogic.Scoring.Rules.Tests.Support.TestInputs;

namespace InnoAndLogic.Scoring.Rules.Tests.Aggregation;

public class NetCashFlowTests {
    [Fact]
    public void ForYear_SubtractsNetIssuanceFromTheChangeInCash() {
        AnnualYear year = Year("2025-12-31") with { ChangeInCash = 100m, NetDebtIssuance = 30m, NetCommonIssuance = -20m, NetPreferredIssuance = 5m };

        Assert.Equal(100m - (30m - 20m + 5m), NetCashFlow.ForYear(year));
    }

    [Fact]
    public void ForYear_WithoutAChangeInCash_IsNull() {
        Assert.Null(NetCashFlow.ForYear(Year("2025-12-31") with { ChangeInCash = null }));
    }

    [Fact]
    public void ForYear_WhenInvalidForNetCashFlow_IsNull() {
        Assert.Null(NetCashFlow.ForYear(Year("2025-12-31") with { ValidForNetCashFlow = false }));
    }

    [Fact]
    public void ForYear_WithAZeroChangeInCash_IsComputed() {
        AnnualYear year = Year("2025-12-31") with { ChangeInCash = 0m, NetDebtIssuance = 0m, NetCommonIssuance = -15m, NetPreferredIssuance = 0m };

        Assert.Equal(15m, NetCashFlow.ForYear(year));
    }
}
