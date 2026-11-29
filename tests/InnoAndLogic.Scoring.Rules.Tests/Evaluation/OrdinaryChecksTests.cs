using System;
using System.Collections.Generic;
using InnoAndLogic.Scoring.Rules.Aggregation;
using InnoAndLogic.Scoring.Rules.Common;
using InnoAndLogic.Scoring.Rules.Evaluation;
using InnoAndLogic.Scoring.Rules.Options;
using Xunit;

namespace InnoAndLogic.Scoring.Rules.Tests.Evaluation;

public class OrdinaryChecksTests {
    private static readonly EvaluationRules Rules = new();

    private static RoeResult Roe(params decimal?[] pcts) {
        List<RoeYear> years = new();
        for (int i = 0; i < pcts.Length; i++)
            years.Add(new RoeYear(new DateOnly(2025 - i, 12, 31), 15m, 100m, pcts[i]));
        return new RoeResult(15m, false, pcts.Length, 15m * pcts.Length, 100m * pcts.Length, years);
    }

    /// <summary>A company passing all 16 checks at a market cap of 1,000,000 and r = u = 1.</summary>
    private static CompanyFigures Passing() => new() {
        ReportingCurrency = "USD",
        HistoryYears = 5,
        Equity = 1_000_000_000m,
        BookValue = 900_000_000m,
        TotalDebt = 100_000_000m,
        AverageNetCashFlow = 60_000m,
        AverageDividends = 40_000m,
        AverageOwnerEarnings = 100_000m,
        LatestOwnerEarnings = 90_000m,
        AdjustedRetainedEarnings = 500m,
        OldestRetainedEarnings = 400m,
        RoeCashFlow = Roe(15m, 15m, 15m, 15m, 15m),
        RoeOwnerEarnings = Roe(15m, 15m, 15m, 15m, 15m),
    };

    private static readonly Conversion Same = new(1m, 1m, null, null, "USD", "USD", 150_000_000m);
    private static readonly Conversion NoRate = new(null, 1m, null, null, "EUR", "USD", 150_000_000m);

    private static CheckResult Check(int number, CompanyFigures figures, Conversion? conversion = null, decimal? marketCap = 1_000_000m) {
        IReadOnlyList<CheckResult> checks = OrdinaryChecks.Evaluate(figures, conversion ?? Same, marketCap, Rules);
        return checks[number - 1];
    }

    private static void AssertOutcome(CheckOutcome expected, int number, CompanyFigures figures, Conversion? conversion = null, decimal? marketCap = 1_000_000m) {
        CheckResult check = Check(number, figures, conversion, marketCap);
        Assert.Equal(number, check.Number);
        Assert.Equal(expected, check.Outcome);
    }

    [Fact]
    public void Evaluate_ReturnsSixteenChecksInOrder() {
        IReadOnlyList<CheckResult> checks = OrdinaryChecks.Evaluate(Passing(), Same, 1_000_000m, Rules);

        Assert.Equal(16, checks.Count);
        for (int i = 0; i < checks.Count; i++) {
            Assert.Equal(i + 1, checks[i].Number);
            Assert.Equal(CheckOutcome.Pass, checks[i].Outcome);
            Assert.False(string.IsNullOrEmpty(checks[i].Name));
            Assert.False(string.IsNullOrEmpty(checks[i].Threshold));
        }
    }

    // 1 debt to equity

    [Fact]
    public void Check1_ComparesDebtToEquityWithAHalf() {
        Assert.Equal(0.1m, Check(1, Passing()).Figure);
        AssertOutcome(CheckOutcome.Fail, 1, Passing() with { TotalDebt = 500_000_000m });
        AssertOutcome(CheckOutcome.NotAvailable, 1, Passing() with { Equity = null });
        AssertOutcome(CheckOutcome.Fail, 1, Passing() with { Equity = 0m });
        AssertOutcome(CheckOutcome.Pass, 1, Passing(), NoRate);
    }

    // 2 book value

    [Fact]
    public void Check2_ComparesTheConvertedBookValueWithTheConvertedFloor() {
        Conversion cad = new(2m, 1.4m, null, null, "USD", "CAD", 150_000_000m * 1.4m);

        AssertOutcome(CheckOutcome.Pass, 2, Passing() with { BookValue = 150_000_001m });
        AssertOutcome(CheckOutcome.Fail, 2, Passing() with { BookValue = 150_000_000m });
        AssertOutcome(CheckOutcome.Pass, 2, Passing() with { BookValue = 110_000_000m }, cad);  // 220M CAD > 210M CAD
        Assert.Equal(220_000_000m, Check(2, Passing() with { BookValue = 110_000_000m }, cad).Figure);
        AssertOutcome(CheckOutcome.NotAvailable, 2, Passing() with { BookValue = null });
        AssertOutcome(CheckOutcome.NotAvailable, 2, Passing(), NoRate);
        AssertOutcome(CheckOutcome.NotAvailable, 2, Passing(), Same with { UsdToPriceRate = null, BookValueFloor = null });
    }

    [Fact]
    public void Check2_ShowsTheFloorInItsCurrency() {
        Conversion cad = new(1m, 1.4m, null, null, "CAD", "CAD", 210_000_000m);

        Assert.Equal("> 210000000 CAD", Check(2, Passing(), cad).Threshold);
        Assert.Equal("> 150000000 USD", Check(2, Passing(), Same with { UsdToPriceRate = null, BookValueFloor = null }).Threshold);
    }

    [Theory]
    [InlineData(null, null, null)]
    [InlineData(null, 5.0, null)]
    [InlineData(10.0, null, 10.0)]
    [InlineData(10.0, 5.0, 5.0)]
    [InlineData(10.0, 50.0, 10.0)]
    public void LowerOwnerEarnings_IgnoresAMissingLatestButNeedsTheAverage(double? average, double? latest, double? expected) {
        Assert.Equal((decimal?)expected, OrdinaryChecks.LowerOwnerEarnings((decimal?)average, (decimal?)latest));
    }

    // 3 price to book

    [Fact]
    public void Check3_ComparesPriceToBookWithThree() {
        AssertOutcome(CheckOutcome.Pass, 3, Passing() with { BookValue = 1_000m }, marketCap: 3_000m);
        AssertOutcome(CheckOutcome.Fail, 3, Passing() with { BookValue = 1_000m }, marketCap: 3_001m);
        AssertOutcome(CheckOutcome.Fail, 3, Passing() with { BookValue = -1m });
        AssertOutcome(CheckOutcome.NotAvailable, 3, Passing(), marketCap: null);
        AssertOutcome(CheckOutcome.NotAvailable, 3, Passing() with { BookValue = null });
        AssertOutcome(CheckOutcome.NotAvailable, 3, Passing() with { BookValue = -1m }, NoRate);
    }

    // 4, 5 averages positive

    [Fact]
    public void Checks4And5_NeedPositiveAverages() {
        AssertOutcome(CheckOutcome.Fail, 4, Passing() with { AverageNetCashFlow = 0m });
        AssertOutcome(CheckOutcome.NotAvailable, 4, Passing() with { AverageNetCashFlow = null });
        AssertOutcome(CheckOutcome.Pass, 4, Passing(), NoRate);
        AssertOutcome(CheckOutcome.Fail, 5, Passing() with { AverageOwnerEarnings = -1m });
        AssertOutcome(CheckOutcome.NotAvailable, 5, Passing() with { AverageOwnerEarnings = null });
    }

    // 6–9 estimated returns

    [Fact]
    public void Check6_NeedsACashFlowReturnOfAtLeastTheMaxPriceTarget() {
        Assert.Equal(10m, Check(6, Passing()).Figure);   // 100 × (60,000 + 40,000) ÷ 1,000,000
        Assert.Equal("≥ 8", Check(6, Passing()).Threshold);
        AssertOutcome(CheckOutcome.Pass, 6, Passing() with { AverageNetCashFlow = 40_000m });    // exactly 8
        AssertOutcome(CheckOutcome.Fail, 6, Passing() with { AverageNetCashFlow = 39_900m });    // 7.99
        AssertOutcome(CheckOutcome.Fail, 6, Passing() with { AverageNetCashFlow = 20_000m });    // 6, above the old 5
        AssertOutcome(CheckOutcome.NotAvailable, 6, Passing() with { AverageDividends = null });
        AssertOutcome(CheckOutcome.NotAvailable, 6, Passing(), marketCap: null);
        AssertOutcome(CheckOutcome.NotAvailable, 6, Passing(), NoRate);
    }

    [Fact]
    public void Checks6And7_FollowTheConfiguredTargetReturn() {
        IReadOnlyList<CheckResult> checks = OrdinaryChecks.Evaluate(Passing(), Same, 1_000_000m, Rules with { MaxPriceTargetReturnPct = 10.5m });

        Assert.Equal(CheckOutcome.Fail, checks[5].Outcome);   // 10 < 10.5
        Assert.Equal(CheckOutcome.Fail, checks[6].Outcome);   // 9 < 10.5
        Assert.Equal("≥ 10.5", checks[5].Threshold);
    }

    [Fact]
    public void Check6_ConvertsTheEarningsIntoThePriceCurrency() {
        Conversion half = Same with { ReportingToPriceRate = 0.5m };

        Assert.Equal(5m, Check(6, Passing(), half).Figure);
        AssertOutcome(CheckOutcome.Fail, 6, Passing(), half);
    }

    [Fact]
    public void Check7_UsesTheLowerOfAverageAndLatestOwnerEarnings() {
        Assert.Equal(9m, Check(7, Passing()).Figure);
        Assert.Equal(10m, Check(7, Passing() with { LatestOwnerEarnings = null }).Figure);
        Assert.Equal(10m, Check(7, Passing() with { LatestOwnerEarnings = 200_000m }).Figure);
        AssertOutcome(CheckOutcome.Pass, 7, Passing() with { LatestOwnerEarnings = 80_000m });   // exactly 8
        AssertOutcome(CheckOutcome.Fail, 7, Passing() with { LatestOwnerEarnings = 79_900m });   // 7.99
        AssertOutcome(CheckOutcome.NotAvailable, 7, Passing() with { AverageOwnerEarnings = null });
        AssertOutcome(CheckOutcome.NotAvailable, 7, Passing(), NoRate);
    }

    [Fact]
    public void Check8_NeedsACashFlowReturnBelowFortyPercent() {
        AssertOutcome(CheckOutcome.Fail, 8, Passing() with { AverageNetCashFlow = 360_000m });   // exactly 40
        AssertOutcome(CheckOutcome.Pass, 8, Passing() with { AverageNetCashFlow = 359_999m });
        AssertOutcome(CheckOutcome.NotAvailable, 8, Passing(), NoRate);
    }

    [Fact]
    public void Check9_UsesTheAverageOwnerEarningsOnly() {
        Assert.Equal(10m, Check(9, Passing() with { LatestOwnerEarnings = 1m }).Figure);
        AssertOutcome(CheckOutcome.Fail, 9, Passing() with { AverageOwnerEarnings = 400_000m });
        AssertOutcome(CheckOutcome.NotAvailable, 9, Passing(), marketCap: null);
    }

    // 10 debt to book

    [Fact]
    public void Check10_ComparesDebtToBookWithOne() {
        AssertOutcome(CheckOutcome.Fail, 10, Passing() with { TotalDebt = 900_000_000m });
        AssertOutcome(CheckOutcome.Fail, 10, Passing() with { BookValue = 0m });
        AssertOutcome(CheckOutcome.NotAvailable, 10, Passing() with { BookValue = null });
        AssertOutcome(CheckOutcome.Pass, 10, Passing(), NoRate);
    }

    // 11–13 retained earnings and history

    [Fact]
    public void Check11_NeedsPositiveAdjustedRetainedEarnings() {
        AssertOutcome(CheckOutcome.Fail, 11, Passing() with { AdjustedRetainedEarnings = 0m });
        AssertOutcome(CheckOutcome.NotAvailable, 11, Passing() with { AdjustedRetainedEarnings = null });
    }

    [Fact]
    public void Check12_NeedsFourYearsAndIsNeverNotAvailable() {
        AssertOutcome(CheckOutcome.Pass, 12, Passing() with { HistoryYears = 4 });
        AssertOutcome(CheckOutcome.Fail, 12, Passing() with { HistoryYears = 3 });
        AssertOutcome(CheckOutcome.Fail, 12, new CompanyFigures());
    }

    [Fact]
    public void Check13_NeedsRetainedEarningsToHaveRisen() {
        Assert.Equal(100m, Check(13, Passing()).Figure);
        AssertOutcome(CheckOutcome.Fail, 13, Passing() with { OldestRetainedEarnings = 500m });
        AssertOutcome(CheckOutcome.NotAvailable, 13, Passing() with { OldestRetainedEarnings = null });
        AssertOutcome(CheckOutcome.NotAvailable, 13, Passing() with { AdjustedRetainedEarnings = null });
    }

    [Fact]
    public void Evaluate_WithNoFigures_IsNotAvailableExceptHistory() {
        IReadOnlyList<CheckResult> checks = OrdinaryChecks.Evaluate(new CompanyFigures(), Same, null, Rules);

        for (int i = 0; i < checks.Count; i++)
            Assert.Equal(checks[i].Number == 12 ? CheckOutcome.Fail : CheckOutcome.NotAvailable, checks[i].Outcome);
    }

    // 14, 15 ROE

    [Fact]
    public void Checks14And15_NeedTenPercentAndFailOnTheSignRule() {
        AssertOutcome(CheckOutcome.Pass, 14, Passing() with { RoeCashFlow = Passing().RoeCashFlow with { Value = 10m } });
        AssertOutcome(CheckOutcome.Fail, 14, Passing() with { RoeCashFlow = Passing().RoeCashFlow with { Value = 9.99m } });
        AssertOutcome(CheckOutcome.Fail, 14, Passing() with { RoeCashFlow = Passing().RoeCashFlow with { SignFail = true } });
        AssertOutcome(CheckOutcome.NotAvailable, 14, Passing() with { RoeCashFlow = RoeResult.Empty });
        AssertOutcome(CheckOutcome.Fail, 15, Passing() with { RoeOwnerEarnings = Passing().RoeOwnerEarnings with { Value = 5m } });
        AssertOutcome(CheckOutcome.NotAvailable, 15, Passing() with { RoeOwnerEarnings = RoeResult.Empty });
        AssertOutcome(CheckOutcome.Pass, 15, Passing(), NoRate);
    }

    [Fact]
    public void Checks14And15_WithASignFailAndNoValue_Fail() {
        RoeResult zeroEquitySum = Passing().RoeOwnerEarnings with { Value = null, SignFail = true };

        AssertOutcome(CheckOutcome.Fail, 15, Passing() with { RoeOwnerEarnings = zeroEquitySum });
    }

    // 16 ROE consistency

    [Theory]
    [InlineData(new double[] { 15, 15, 15, 15, 15 }, CheckOutcome.Pass)]
    [InlineData(new double[] { 15, 15, 15, 15, 5 }, CheckOutcome.Pass)]       // one miss allowed (5 − 4)
    [InlineData(new double[] { 15, 15, 15, 5, 5 }, CheckOutcome.Fail)]
    [InlineData(new double[] { 10, 10, 10, 10, 0 }, CheckOutcome.Pass)]       // ≥ 10 passes a year
    [InlineData(new double[] { 15, 15, 15, 15, 5, 5, 5 }, CheckOutcome.Pass)] // only the newest 5 count
    [InlineData(new double[] { 15, 15, 15 }, CheckOutcome.Pass)]              // 3 usable: needs 2
    [InlineData(new double[] { 15, 15, 5 }, CheckOutcome.Pass)]
    [InlineData(new double[] { 15, 5, 5 }, CheckOutcome.Fail)]
    [InlineData(new double[] { 15, 15 }, CheckOutcome.NotAvailable)]          // fewer than 3 usable
    [InlineData(new double[] { }, CheckOutcome.NotAvailable)]
    public void Check16_CountsTheNewestYearsAtTenPercent(double[] pcts, CheckOutcome expected) {
        decimal?[] yearPcts = new decimal?[pcts.Length];
        for (int i = 0; i < pcts.Length; i++)
            yearPcts[i] = (decimal)pcts[i];

        AssertOutcome(expected, 16, Passing() with { RoeOwnerEarnings = Roe(yearPcts) });
    }

    [Fact]
    public void Check16_ANegativeEquityYearCantPass() {
        AssertOutcome(CheckOutcome.Fail, 16, Passing() with { RoeOwnerEarnings = Roe(15m, 15m, 15m, null, null) });
    }

    [Fact]
    public void Check16_ReportsThePassingYears() {
        Assert.Equal(4m, Check(16, Passing() with { RoeOwnerEarnings = Roe(15m, 15m, 15m, 15m, 5m) }).Figure);
    }
}
