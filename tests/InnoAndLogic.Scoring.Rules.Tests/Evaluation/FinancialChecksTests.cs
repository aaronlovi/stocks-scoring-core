using System;
using System.Collections.Generic;
using InnoAndLogic.Scoring.Rules.Aggregation;
using InnoAndLogic.Scoring.Rules.Common;
using InnoAndLogic.Scoring.Rules.Evaluation;
using InnoAndLogic.Scoring.Rules.Options;
using Xunit;

namespace InnoAndLogic.Scoring.Rules.Tests.Evaluation;

public class FinancialChecksTests {
    private static readonly EvaluationRules Rules = new();
    private static readonly Conversion Same = new(1m, 1m, null, null, "USD", "USD", 150_000_000m);
    private static readonly Conversion NoRate = new(null, 1m, null, null, "EUR", "USD", 150_000_000m);
    private static readonly Conversion NoUsd = new(1m, null, null, null, "CAD", "CAD", null);

    private static RoeResult Roe(decimal value) =>
        new(value, false, 5, value * 5m, 500m, new List<RoeYear>());

    /// <summary>A bank passing all 16 financial checks at a market cap of 1,000,000,000 and r = u = 1.</summary>
    private static CompanyFigures Passing(FinancialGroup group = FinancialGroup.Bank) => new() {
        ReportingCurrency = "USD",
        Group = group,
        HistoryYears = 5,
        BookValue = 800_000_000m,
        AdjustedRetainedEarnings = 500m,
        OldestRetainedEarnings = 400m,
        Financial = new FinancialFigures {
            EquityToAssetsPct = 31m,
            TangibleCommonEquity = 1_000_000_000m,
            BookMultiple = 1.5m,
            AverageNetIncome = 100_000_000m,
            AverageEconomicEarnings = 90_000_000m,
            LowerEarnings = 90_000_000m,
            Payout = 0.5m,
            Quality = 0.9m,
            QualityYears = 5,
            Growth = 0.08m,
            GrowthYears = 5,
            RoeNetIncome = Roe(12m),
            RoeEconomic = Roe(11m),
            ConsistencyYears = 5,
            ConsistencyPassingYears = 4,
        },
    };

    private static CompanyFigures WithFinancial(Func<FinancialFigures, FinancialFigures> change) {
        CompanyFigures figures = Passing();
        return figures with { Financial = change(figures.Financial!) };
    }

    private static CheckResult Check(int number, CompanyFigures figures, Conversion? conversion = null, decimal? marketCap = 1_000_000_000m) =>
        FinancialChecks.Evaluate(figures, conversion ?? Same, marketCap, Rules)[number - 1];

    private static void AssertOutcome(CheckOutcome expected, int number, CompanyFigures figures, Conversion? conversion = null, decimal? marketCap = 1_000_000_000m) {
        CheckResult check = Check(number, figures, conversion, marketCap);
        Assert.Equal(number, check.Number);
        Assert.Equal(expected, check.Outcome);
    }

    [Fact]
    public void Evaluate_ReturnsSixteenPassingChecksInOrder() {
        IReadOnlyList<CheckResult> checks = FinancialChecks.Evaluate(Passing(), Same, 1_000_000_000m, Rules);

        Assert.Equal(16, checks.Count);
        for (int i = 0; i < checks.Count; i++) {
            Assert.Equal(i + 1, checks[i].Number);
            Assert.Equal(CheckOutcome.Pass, checks[i].Outcome);
            Assert.False(string.IsNullOrEmpty(checks[i].Name));
        }
    }

    [Theory]
    [InlineData(FinancialGroup.Bank, 5.0, CheckOutcome.Pass)]
    [InlineData(FinancialGroup.Bank, 4.99, CheckOutcome.Fail)]
    [InlineData(FinancialGroup.Lender, 10.0, CheckOutcome.Pass)]
    [InlineData(FinancialGroup.Lender, 9.99, CheckOutcome.Fail)]
    [InlineData(FinancialGroup.Insurer, 5.0, CheckOutcome.Pass)]
    [InlineData(FinancialGroup.Investment, 30.0, CheckOutcome.Pass)]
    [InlineData(FinancialGroup.Investment, 29.99, CheckOutcome.Fail)]
    public void F1_UsesTheGroupsCapitalThreshold(FinancialGroup group, double pct, CheckOutcome expected) {
        CompanyFigures figures = Passing(group);
        figures = figures with { Financial = figures.Financial! with { EquityToAssetsPct = (decimal)pct } };

        AssertOutcome(expected, 1, figures);
    }

    [Fact]
    public void F1_FailsOnNonPositiveNetAssetsAndIsNotAvailableWithoutTheRatio() {
        AssertOutcome(CheckOutcome.Fail, 1, WithFinancial(f => f with { EquityToAssetsPct = null, NetAssetsNonPositive = true }));
        AssertOutcome(CheckOutcome.NotAvailable, 1, WithFinancial(f => f with { EquityToAssetsPct = null }));
        AssertOutcome(CheckOutcome.Pass, 1, Passing(), NoRate);
    }

    [Fact]
    public void F2_ComparesTangibleEquityWithTheFloor() {
        AssertOutcome(CheckOutcome.Fail, 2, WithFinancial(f => f with { TangibleCommonEquity = 150_000_000m }));
        AssertOutcome(CheckOutcome.Pass, 2, WithFinancial(f => f with { TangibleCommonEquity = null }));   // book value 800M
        AssertOutcome(CheckOutcome.NotAvailable, 2, WithFinancial(f => f with { TangibleCommonEquity = null }) with { BookValue = null });
        AssertOutcome(CheckOutcome.NotAvailable, 2, Passing(), NoRate);
        AssertOutcome(CheckOutcome.NotAvailable, 2, Passing(), NoUsd);
        Assert.Equal(2_000_000_000m, Check(2, Passing(), Same with { ReportingToPriceRate = 2m }).Figure);
        Assert.Equal("> 150000000 USD", Check(2, Passing(), NoUsd).Threshold);
    }

    [Fact]
    public void F3_ComparesTheMarketCapWithTheMultipleOfTangibleEquity() {
        Assert.Equal(1m, Check(3, Passing()).Figure);
        AssertOutcome(CheckOutcome.Pass, 3, WithFinancial(f => f with { BookMultiple = 1m }));
        AssertOutcome(CheckOutcome.Fail, 3, WithFinancial(f => f with { BookMultiple = 0.99m }));
        AssertOutcome(CheckOutcome.Fail, 3, WithFinancial(f => f with { BookMultiple = 0m }));
        AssertOutcome(CheckOutcome.Fail, 3, WithFinancial(f => f with { TangibleCommonEquity = -1m }));
        AssertOutcome(CheckOutcome.NotAvailable, 3, WithFinancial(f => f with { BookMultiple = null }));
        AssertOutcome(CheckOutcome.NotAvailable, 3, Passing(), marketCap: null);
        AssertOutcome(CheckOutcome.NotAvailable, 3, Passing(), NoRate);
    }

    [Fact]
    public void F3_FailsOnEitherRoeSignFailEvenWithoutAMultiple() {
        AssertOutcome(CheckOutcome.Fail, 3, WithFinancial(f => f with { BookMultiple = null, RoeNetIncome = f.RoeNetIncome with { SignFail = true } }));
        AssertOutcome(CheckOutcome.Fail, 3, WithFinancial(f => f with { BookMultiple = null, RoeEconomic = f.RoeEconomic with { SignFail = true } }));
        AssertOutcome(CheckOutcome.NotAvailable, 3, WithFinancial(f => f with { RoeEconomic = f.RoeEconomic with { SignFail = true } }), marketCap: null);
    }

    [Fact]
    public void F4AndF5_NeedPositiveAverages() {
        AssertOutcome(CheckOutcome.Fail, 4, WithFinancial(f => f with { AverageNetIncome = 0m }));
        AssertOutcome(CheckOutcome.NotAvailable, 4, WithFinancial(f => f with { AverageNetIncome = null }));
        AssertOutcome(CheckOutcome.Fail, 5, WithFinancial(f => f with { AverageEconomicEarnings = -1m }));
        AssertOutcome(CheckOutcome.NotAvailable, 5, WithFinancial(f => f with { AverageEconomicEarnings = null }));
    }

    [Fact]
    public void F6ToF8_CompareTheEarningsYields() {
        Assert.Equal(10m, Check(6, Passing()).Figure);
        AssertOutcome(CheckOutcome.Fail, 6, WithFinancial(f => f with { AverageNetIncome = 50_000_000m }));          // exactly 5
        AssertOutcome(CheckOutcome.NotAvailable, 6, Passing(), NoRate);
        Assert.Equal(9m, Check(7, Passing()).Figure);
        AssertOutcome(CheckOutcome.Pass, 7, WithFinancial(f => f with { LowerEarnings = 80_000_000m }));             // exactly 8 (≥, as checks 6 and 7)
        AssertOutcome(CheckOutcome.Fail, 7, WithFinancial(f => f with { LowerEarnings = 79_900_000m }));             // 7.99
        AssertOutcome(CheckOutcome.NotAvailable, 7, WithFinancial(f => f with { LowerEarnings = null }));
        AssertOutcome(CheckOutcome.Fail, 8, WithFinancial(f => f with { AverageNetIncome = 400_000_000m }));         // exactly 40
        AssertOutcome(CheckOutcome.NotAvailable, 8, Passing(), marketCap: null);
    }

    [Fact]
    public void F7_FollowsTheConfiguredYield() {
        IReadOnlyList<CheckResult> checks = FinancialChecks.Evaluate(Passing(), Same, 1_000_000_000m, Rules with { FinancialLowerEarningsYieldPct = 9.5m });

        Assert.Equal(CheckOutcome.Fail, checks[6].Outcome);
    }

    [Fact]
    public void F9_ComparesThePayoutWithSeventyPercent() {
        AssertOutcome(CheckOutcome.Pass, 9, WithFinancial(f => f with { Payout = 0.7m }));
        AssertOutcome(CheckOutcome.Fail, 9, WithFinancial(f => f with { Payout = 0.71m }));
        AssertOutcome(CheckOutcome.Fail, 9, WithFinancial(f => f with { LowerEarnings = 0m, Payout = null }));
        AssertOutcome(CheckOutcome.NotAvailable, 9, WithFinancial(f => f with { LowerEarnings = null, Payout = null }));
        AssertOutcome(CheckOutcome.NotAvailable, 9, WithFinancial(f => f with { Payout = null }));
    }

    [Fact]
    public void F10_ComparesTheQualityWithEightyPercent() {
        AssertOutcome(CheckOutcome.Pass, 10, WithFinancial(f => f with { Quality = 0.8m }));
        AssertOutcome(CheckOutcome.Fail, 10, WithFinancial(f => f with { Quality = 0.79m }));
        AssertOutcome(CheckOutcome.Fail, 10, WithFinancial(f => f with { Quality = null, QualityDenominatorNonPositive = true }));
        AssertOutcome(CheckOutcome.NotAvailable, 10, WithFinancial(f => f with { Quality = null, QualityYears = 2 }));
    }

    [Fact]
    public void F11AndF12_AreTheOrdinaryChecks() {
        AssertOutcome(CheckOutcome.Fail, 11, Passing() with { AdjustedRetainedEarnings = -1m });
        AssertOutcome(CheckOutcome.NotAvailable, 11, Passing() with { AdjustedRetainedEarnings = null });
        AssertOutcome(CheckOutcome.Fail, 12, Passing() with { HistoryYears = 3 });
    }

    [Fact]
    public void F13_ComparesTheGrowthWithSevenPercent() {
        AssertOutcome(CheckOutcome.Pass, 13, WithFinancial(f => f with { Growth = 0.07m }));
        AssertOutcome(CheckOutcome.Fail, 13, WithFinancial(f => f with { Growth = 0.0699m }));
        AssertOutcome(CheckOutcome.NotAvailable, 13, WithFinancial(f => f with { Growth = null }));
    }

    [Fact]
    public void F14AndF15_AreRoeChecksWithTheSignRule() {
        AssertOutcome(CheckOutcome.Pass, 14, WithFinancial(f => f with { RoeNetIncome = Roe(10m) }));
        AssertOutcome(CheckOutcome.Fail, 14, WithFinancial(f => f with { RoeNetIncome = Roe(9.9m) }));
        AssertOutcome(CheckOutcome.Fail, 14, WithFinancial(f => f with { RoeNetIncome = Roe(20m) with { SignFail = true } }));
        AssertOutcome(CheckOutcome.NotAvailable, 14, WithFinancial(f => f with { RoeNetIncome = RoeResult.Empty }));
        AssertOutcome(CheckOutcome.Fail, 15, WithFinancial(f => f with { RoeEconomic = Roe(5m) }));
        AssertOutcome(CheckOutcome.NotAvailable, 15, WithFinancial(f => f with { RoeEconomic = RoeResult.Empty }));
    }

    [Theory]
    [InlineData(5, 4, CheckOutcome.Pass)]
    [InlineData(5, 3, CheckOutcome.Fail)]
    [InlineData(3, 2, CheckOutcome.Pass)]
    [InlineData(3, 1, CheckOutcome.Fail)]
    [InlineData(2, 2, CheckOutcome.NotAvailable)]
    [InlineData(0, 0, CheckOutcome.NotAvailable)]
    public void F16_AllowsOneMiss(int years, int passingYears, CheckOutcome expected) {
        AssertOutcome(expected, 16, WithFinancial(f => f with { ConsistencyYears = years, ConsistencyPassingYears = passingYears }));
    }

    [Fact]
    public void Evaluate_WithoutFinancialFigures_IsNotAvailableExceptHistory() {
        IReadOnlyList<CheckResult> checks = FinancialChecks.Evaluate(new CompanyFigures { Group = FinancialGroup.Bank }, Same, null, Rules);

        foreach (CheckResult check in checks)
            Assert.Equal(check.Number == 12 ? CheckOutcome.Fail : CheckOutcome.NotAvailable, check.Outcome);
    }
}
