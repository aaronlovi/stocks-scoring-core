using InnoAndLogic.Scoring.Rules.Aggregation;
using InnoAndLogic.Scoring.Rules.Evaluation;
using InnoAndLogic.Scoring.Rules.Input;
using InnoAndLogic.Scoring.Rules.Options;
using Xunit;
using static InnoAndLogic.Scoring.Rules.Tests.Support.TestInputs;

namespace InnoAndLogic.Scoring.Rules.Tests.Evaluation;

public class ConversionTests {
    private static readonly EvaluationRules Rules = new();

    private static CompanyFigures FiguresIn(string currency) => new() { ReportingCurrency = currency };

    private static MarketInput CadMarket() => Market() with { PriceCurrency = "CAD" };

    [Fact]
    public void Resolve_WithTheSameCurrency_UsesOneAndNoRate() {
        Conversion conversion = Conversion.Resolve(FiguresIn("USD"), Market(), Rules);

        Assert.Equal(1m, conversion.ReportingToPriceRate);
        Assert.Equal(1m, conversion.UsdToPriceRate);
        Assert.Null(conversion.ReportingToPriceUsed);
        Assert.Null(conversion.UsdToPriceUsed);
        Assert.False(conversion.FxMissing);
        Assert.Equal(150_000_000m, conversion.BookValueFloor);
    }

    [Fact]
    public void Resolve_WithARateOnTheTarget_UsesIt() {
        FxConversion rate = Rate(1.396m, "2026-10-31");
        MarketInput market = CadMarket() with { ReportingToPrice = rate, UsdToPrice = rate };

        Conversion conversion = Conversion.Resolve(FiguresIn("USD"), market, Rules);

        Assert.Equal(1.396m, conversion.ReportingToPriceRate);
        Assert.Same(rate, conversion.ReportingToPriceUsed);
        Assert.Equal(1.396m, conversion.UsdToPriceRate);
        Assert.Equal(150_000_000m * 1.396m, conversion.BookValueFloor);
        Assert.False(conversion.FxMissing);
    }

    [Fact]
    public void Resolve_WithARateSevenDaysBeforeTheTarget_UsesIt() {
        MarketInput market = CadMarket() with { ReportingToPrice = Rate(1.39m, "2026-10-24"), UsdToPrice = Rate(1.39m, "2026-10-24") };

        Assert.Equal(1.39m, Conversion.Resolve(FiguresIn("USD"), market, Rules).ReportingToPriceRate);
    }

    [Fact]
    public void Resolve_WithARateEightDaysBeforeTheTarget_HasNoRate() {
        MarketInput market = CadMarket() with { ReportingToPrice = Rate(1.39m, "2026-10-23"), UsdToPrice = Rate(1.39m, "2026-10-23") };

        Conversion conversion = Conversion.Resolve(FiguresIn("USD"), market, Rules);

        Assert.Null(conversion.ReportingToPriceRate);
        Assert.Null(conversion.ReportingToPriceUsed);
        Assert.Null(conversion.BookValueFloor);
        Assert.True(conversion.FxMissing);
    }

    [Fact]
    public void Resolve_WithARateAfterTheTarget_HasNoRate() {
        MarketInput market = CadMarket() with { ReportingToPrice = Rate(1.4m, "2026-11-27") };

        Assert.Null(Conversion.Resolve(FiguresIn("USD"), market, Rules).ReportingToPriceRate);
    }

    [Fact]
    public void Resolve_OnAMonthsLastDay_TargetsThePreviousMonthEnd() {
        MarketInput onTheDay = CadMarket() with { ScoringDate = Date("2026-10-31"), ReportingToPrice = Rate(1.4m, "2026-10-31") };
        MarketInput previous = CadMarket() with { ScoringDate = Date("2026-10-31"), ReportingToPrice = Rate(1.4m, "2026-09-30") };

        Assert.Null(Conversion.Resolve(FiguresIn("USD"), onTheDay, Rules).ReportingToPriceRate);
        Assert.Equal(1.4m, Conversion.Resolve(FiguresIn("USD"), previous, Rules).ReportingToPriceRate);
    }

    [Fact]
    public void Resolve_WithoutARate_IsFxMissingAndNeverOne() {
        Conversion conversion = Conversion.Resolve(FiguresIn("EUR"), Market(), Rules);

        Assert.Null(conversion.ReportingToPriceRate);
        Assert.Equal(1m, conversion.UsdToPriceRate);
        Assert.True(conversion.FxMissing);
        Assert.Equal("EUR", conversion.ReportingCurrency);
    }

    [Fact]
    public void Resolve_WithoutAUsdRate_HasNoFloorAndIsFxMissing() {
        Conversion conversion = Conversion.Resolve(FiguresIn("CAD"), CadMarket(), Rules);

        Assert.Equal(1m, conversion.ReportingToPriceRate);
        Assert.Null(conversion.UsdToPriceRate);
        Assert.Null(conversion.BookValueFloor);
        Assert.True(conversion.FxMissing);
    }

    [Fact]
    public void Resolve_WithAnOverrideEqualToThePriceCurrency_UsesOne() {
        MarketInput market = Market() with { ReportingCurrencyOverride = "USD" };

        Conversion conversion = Conversion.Resolve(FiguresIn("CAD"), market, Rules);

        Assert.Equal(1m, conversion.ReportingToPriceRate);
        Assert.Equal("USD", conversion.ReportingCurrency);
    }

    [Fact]
    public void Resolve_WithAnOverride_ConvertsFromTheOverrideCurrency() {
        MarketInput market = CadMarket() with { ReportingCurrencyOverride = "EUR", ReportingToPrice = Rate(1.55m, "2026-10-30"), UsdToPrice = Rate(1.39m, "2026-10-30") };

        Conversion conversion = Conversion.Resolve(FiguresIn("CAD"), market, Rules);

        Assert.Equal(1.55m, conversion.ReportingToPriceRate);
        Assert.Equal("EUR", conversion.ReportingCurrency);
    }

    [Fact]
    public void Resolve_WithAShorterLag_AppliesIt() {
        MarketInput market = CadMarket() with { ReportingToPrice = Rate(1.39m, "2026-10-30") };

        Assert.Null(Conversion.Resolve(FiguresIn("USD"), market, Rules with { MaxFxRateLagDays = 0 }).ReportingToPriceRate);
    }

    // --- market cap ---

    [Fact]
    public void MarketCap_IsPriceTimesShares() {
        Assert.Equal(12_500_000m, Conversion.MarketCap(Market(price: 12.5m, shares: 1_000_000)));
    }

    [Theory]
    [InlineData(null, 1_000L)]
    [InlineData(0.0, 1_000L)]
    [InlineData(-1.0, 1_000L)]
    [InlineData(10.0, null)]
    [InlineData(10.0, 0L)]
    [InlineData(10.0, -5L)]
    public void MarketCap_WithoutAPositivePriceAndShareCount_IsNull(double? price, long? shares) {
        Assert.Null(Conversion.MarketCap(Market(price: (decimal?)price, shares: shares)));
    }

    // --- scaling ---

    [Fact]
    public void Scale_MultipliesAmountsAndKeepsRatiosAndCounts() {
        CompanyFigures figures = Aggregator.Aggregate(Bank("2025-12-31", "2024-12-31", "2023-12-31", "2022-12-31"), new AggregationRules()).Value!;

        CompanyFigures scaled = Conversion.Scale(figures, 2m, "CAD");

        Assert.Equal("CAD", scaled.ReportingCurrency);
        Assert.Equal(figures.Equity * 2m, scaled.Equity);
        Assert.Equal(figures.Goodwill * 2m, scaled.Goodwill);
        Assert.Equal(figures.BookValue * 2m, scaled.BookValue);
        Assert.Equal(figures.TotalDebt * 2m, scaled.TotalDebt);
        Assert.Equal(figures.AverageOwnerEarnings * 2m, scaled.AverageOwnerEarnings);
        Assert.Equal(figures.AdjustedRetainedEarnings * 2m, scaled.AdjustedRetainedEarnings);
        Assert.Equal(figures.Years[0].Capex * 2m, scaled.Years[0].Capex);
        Assert.Equal(figures.RoeOwnerEarnings.SumNumerator * 2m, scaled.RoeOwnerEarnings.SumNumerator);
        Assert.Equal(figures.RoeOwnerEarnings.Years[0].AverageEquity * 2m, scaled.RoeOwnerEarnings.Years[0].AverageEquity);
        Assert.Equal(figures.RoeOwnerEarnings.Value, scaled.RoeOwnerEarnings.Value);
        Assert.Equal(figures.RoeOwnerEarnings.Years[0].Pct, scaled.RoeOwnerEarnings.Years[0].Pct);
        Assert.Equal(figures.HistoryYears, scaled.HistoryYears);
        FinancialFigures financial = figures.Financial!;
        FinancialFigures scaledFinancial = scaled.Financial!;
        Assert.Equal(financial.AverageNetIncome * 2m, scaledFinancial.AverageNetIncome);
        Assert.Equal(financial.LowerEarnings * 2m, scaledFinancial.LowerEarnings);
        Assert.Equal(financial.TangibleCommonEquity * 2m, scaledFinancial.TangibleCommonEquity);
        Assert.Equal(financial.Years[0].AverageCommonEquity * 2m, scaledFinancial.Years[0].AverageCommonEquity);
        Assert.Equal(financial.RoeEconomic.SumNumerator * 2m, scaledFinancial.RoeEconomic.SumNumerator);
        Assert.Equal(financial.Payout, scaledFinancial.Payout);
        Assert.Equal(financial.Quality, scaledFinancial.Quality);
        Assert.Equal(financial.Growth, scaledFinancial.Growth);
        Assert.Equal(financial.EquityToAssetsPct, scaledFinancial.EquityToAssetsPct);
        Assert.Equal(financial.BookMultiple, scaledFinancial.BookMultiple);
    }

    [Fact]
    public void Scale_ByOne_ReturnsTheSameFigures() {
        CompanyFigures figures = new() { ReportingCurrency = "USD", Equity = 5m };

        Assert.Same(figures, Conversion.Scale(figures, 1m, "USD"));
    }
}
