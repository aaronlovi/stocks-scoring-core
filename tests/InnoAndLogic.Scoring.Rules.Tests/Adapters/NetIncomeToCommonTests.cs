using InnoAndLogic.Scoring.Rules.Adapters;
using Xunit;

namespace InnoAndLogic.Scoring.Rules.Tests.Adapters;

public class NetIncomeToCommonTests {
    [Theory]
    [InlineData(117)] // |100 − 117| ≤ 0.15 × 117
    [InlineData(87)]  // |100 − 87| ≤ 0.15 × 100
    public void Reconcile_WithinFifteenPercentOfEpsTimesShares_IsTheCandidate(int epsTimesShares) {
        Assert.Equal(100m, NetIncomeToCommon.Reconcile(100m, epsTimesShares, 400m));
    }

    [Fact]
    public void Reconcile_JustOutsideFifteenPercent_FallsToTheCashFlowNetIncome() {
        // |100 − 118| > 0.15 × 118, so the cash-flow figure decides: 118 is closer to 120
        Assert.Equal(118m, NetIncomeToCommon.Reconcile(100m, 118m, 120m));
    }

    [Fact]
    public void Reconcile_OffEps_TakesWhicheverIsCloserToTheCashFlowNetIncome() {
        Assert.Equal(150m, NetIncomeToCommon.Reconcile(100m, 150m, 160m));
        Assert.Equal(100m, NetIncomeToCommon.Reconcile(100m, 150m, 95m));
    }

    [Fact]
    public void Reconcile_OffEps_OnATie_IsTheCandidate() {
        Assert.Equal(100m, NetIncomeToCommon.Reconcile(100m, 150m, 125m));
    }

    [Fact]
    public void Reconcile_OffEps_WhenTheCloserIsOverHalfOffTheCashFlowNetIncome_IsNull() {
        Assert.Null(NetIncomeToCommon.Reconcile(100m, 150m, 400m));
    }

    [Theory]
    [InlineData(null)]
    [InlineData(0)] // a zero cash-flow net income counts as none
    public void Reconcile_OffEps_WithoutCashFlowNetIncome_AllowsTwentyFivePercent(int? cashFlowNetIncome) {
        // within 25% of the larger: |100 − 133| ≤ 33.25, but |100 − 134| > 33.5
        Assert.Equal(100m, NetIncomeToCommon.Reconcile(100m, 133m, cashFlowNetIncome));
        Assert.Null(NetIncomeToCommon.Reconcile(100m, 134m, cashFlowNetIncome));
    }

    [Theory]
    [InlineData(null)]
    [InlineData(0)]
    [InlineData(150)] // within half of the larger: |100 − 150| ≤ 75
    public void Reconcile_WithoutEps_IsTheCandidateUnlessTheCashFlowNetIncomeIsFarOff(int? cashFlowNetIncome) {
        Assert.Equal(100m, NetIncomeToCommon.Reconcile(100m, null, cashFlowNetIncome));
    }

    [Fact]
    public void Reconcile_WithoutEps_WhenTheCashFlowNetIncomeIsOverHalfOff_IsNull() {
        Assert.Null(NetIncomeToCommon.Reconcile(100m, null, 201m));
    }

    [Fact]
    public void Reconcile_WhenAllAreZero_IsZero() {
        Assert.Equal(0m, NetIncomeToCommon.Reconcile(0m, 0m, 0m));
    }

    [Fact]
    public void Reconcile_ComparesAgainstTheLargerMagnitude_SoLossesWork() {
        Assert.Equal(-100m, NetIncomeToCommon.Reconcile(-100m, -115m, null));
        Assert.Null(NetIncomeToCommon.Reconcile(-100m, 100m, null));
    }
}
