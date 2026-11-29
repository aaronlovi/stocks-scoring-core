using InnoAndLogic.Scoring.Rules.Adapters;
using InnoAndLogic.Scoring.Rules.Input;
using Xunit;
using static InnoAndLogic.Scoring.Rules.Tests.Support.TestInputs;

namespace InnoAndLogic.Scoring.Rules.Tests.Adapters;

public class EconomicEarningsGuardsTests {
    // A raise without shares: 200 issued (> 10% of 1,000) while shares grow 100 → 102 (< 5%)
    private static EconomicEarningsGuardInput Raise() => new(
        Opening: Sheet("2024-12-31") with { Equity = 1_000m },
        Closing: Sheet("2025-12-31") with { Equity = 1_300m },
        OpeningShares: 100m,
        ClosingShares: 102m,
        ReferenceShares: 100m,
        NetCommonIssuance: 200m,
        CommonDividends: 50m,
        ExcludeAoci: false);

    // A takeover: shares grow 100 → 150 while only 100 is issued (< 0.8 × 50 × 1,000/100 = 400)
    private static EconomicEarningsGuardInput Takeover() => Raise() with { ClosingShares = 150m, NetCommonIssuance = 100m };

    [Fact]
    public void Evaluate_ARaiseWithoutShares_GivesThePerShareForm() {
        EconomicEarningsGuardResult result = EconomicEarningsGuards.Evaluate(Raise());

        // (1,300/102 − 1,000/100) × 102 + 50 = 1,300 − 1,020 + 50
        Assert.True(result.Applied);
        Assert.Equal(330m, decimal.Round(result.Value!.Value, 10));
    }

    [Fact]
    public void Evaluate_ARaise_TakesPreferredOutOfEachSideWhenBothSheetsHaveIt() {
        EconomicEarningsGuardInput input = Raise() with {
            Opening = Raise().Opening with { PreferredValue = 100m },
            Closing = Raise().Closing with { PreferredValue = 100m },
        };

        // (1,200/102 − 900/100) × 102 + 50
        Assert.Equal(332m, decimal.Round(EconomicEarningsGuards.Evaluate(input).Value!.Value, 10));
    }

    [Theory]
    [InlineData(100, null)]
    [InlineData(100, 0)]
    [InlineData(0, 100)]
    [InlineData(-5, 100)]
    public void Evaluate_ARaise_IgnoresPreferredUnlessBothSheetsHaveItAboveZero(int? openingPreferred, int? closingPreferred) {
        EconomicEarningsGuardInput input = Raise() with {
            Opening = Raise().Opening with { PreferredValue = openingPreferred },
            Closing = Raise().Closing with { PreferredValue = closingPreferred },
        };

        Assert.Equal(330m, decimal.Round(EconomicEarningsGuards.Evaluate(input).Value!.Value, 10));
    }

    [Fact]
    public void Evaluate_ARaise_WhenAociIsExcluded_TakesTheAociChangeOut() {
        EconomicEarningsGuardInput input = Raise() with {
            Opening = Raise().Opening with { Aoci = -20m },
            Closing = Raise().Closing with { Aoci = -50m },
            ExcludeAoci = true,
        };

        // Q-30: 330 − (−50 − (−20))
        Assert.Equal(360m, decimal.Round(EconomicEarningsGuards.Evaluate(input).Value!.Value, 10));
    }

    [Theory]
    [InlineData(false, -20, -50)]
    [InlineData(true, null, -50)]
    [InlineData(true, -20, null)]
    public void Evaluate_ARaise_KeepsTheAociChangeWhenNotExcludedOrNotOnBothSheets(bool excludeAoci, int? openingAoci, int? closingAoci) {
        EconomicEarningsGuardInput input = Raise() with {
            Opening = Raise().Opening with { Aoci = openingAoci },
            Closing = Raise().Closing with { Aoci = closingAoci },
            ExcludeAoci = excludeAoci,
        };

        Assert.Equal(330m, decimal.Round(EconomicEarningsGuards.Evaluate(input).Value!.Value, 10));
    }

    [Fact]
    public void Evaluate_ATakeover_IsAppliedWithNoValue() {
        EconomicEarningsGuardResult result = EconomicEarningsGuards.Evaluate(Takeover());

        Assert.True(result.Applied);
        Assert.Null(result.Value);
    }

    [Fact]
    public void Evaluate_ShareGrowthPaidForInCash_IsNotATakeover() {
        Assert.False(EconomicEarningsGuards.Evaluate(Takeover() with { NetCommonIssuance = 400m }).Applied);
    }

    [Fact]
    public void Evaluate_IssuanceAtTenPercentOfOpeningEquity_IsNotARaise() {
        Assert.False(EconomicEarningsGuards.Evaluate(Raise() with { NetCommonIssuance = 100m }).Applied);
    }

    [Fact]
    public void Evaluate_SharesUpExactlyFivePercent_IsNeitherARaiseNorATakeover() {
        Assert.False(EconomicEarningsGuards.Evaluate(Raise() with { ClosingShares = 105m }).Applied);
        Assert.False(EconomicEarningsGuards.Evaluate(Takeover() with { ClosingShares = 105m }).Applied);
    }

    [Theory]
    [InlineData(49, 102)]
    [InlineData(100, 201)]
    public void Evaluate_AShareCountOutsideHalfToTwiceTheReference_IsNotApplied(int openingShares, int closingShares) {
        Assert.False(EconomicEarningsGuards.Evaluate(Raise() with { OpeningShares = openingShares, ClosingShares = closingShares }).Applied);
    }

    [Fact]
    public void Evaluate_ShareCountsAtHalfAndTwiceTheReference_AreAccepted() {
        EconomicEarningsGuardInput input = Raise() with { OpeningShares = 100m, ClosingShares = 102m, ReferenceShares = 51m };

        Assert.True(EconomicEarningsGuards.Evaluate(input).Applied);
        Assert.True(EconomicEarningsGuards.Evaluate(input with { ReferenceShares = 200m }).Applied);
    }

    [Fact]
    public void Evaluate_WithAMissingFigure_IsNotApplied() {
        Assert.False(EconomicEarningsGuards.Evaluate(Raise() with { Opening = Raise().Opening with { Equity = null } }).Applied);
        Assert.False(EconomicEarningsGuards.Evaluate(Raise() with { Closing = Raise().Closing with { Equity = null } }).Applied);
        Assert.False(EconomicEarningsGuards.Evaluate(Raise() with { OpeningShares = null }).Applied);
        Assert.False(EconomicEarningsGuards.Evaluate(Raise() with { ClosingShares = null }).Applied);
        Assert.False(EconomicEarningsGuards.Evaluate(Raise() with { ReferenceShares = null }).Applied);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-100)]
    public void Evaluate_WithANonPositiveReference_IsNotApplied(int referenceShares) {
        Assert.False(EconomicEarningsGuards.Evaluate(Raise() with { ReferenceShares = referenceShares }).Applied);
    }

    [Fact]
    public void Evaluate_WhenNotApplied_HasNoValue() {
        Assert.Equal(EconomicEarningsGuardResult.NotApplied, EconomicEarningsGuards.Evaluate(Raise() with { NetCommonIssuance = 0m }));
    }

    [Fact]
    public void Evaluate_WithNullInput_Throws() {
        Assert.Throws<System.ArgumentNullException>(() => EconomicEarningsGuards.Evaluate(null!));
    }
}
