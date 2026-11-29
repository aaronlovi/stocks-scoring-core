using InnoAndLogic.Scoring.Rules.Aggregation;
using InnoAndLogic.Scoring.Rules.Common;
using InnoAndLogic.Scoring.Rules.Evaluation;
using InnoAndLogic.Scoring.Rules.Options;
using Xunit;

namespace InnoAndLogic.Scoring.Rules.Tests.Evaluation;

public class MaxPriceTests {
    private static readonly EvaluationRules Rules = new();
    private static readonly Conversion Same = new(1m, 1m, null, null, "USD", "USD", 150_000_000m);

    private static CompanyFigures Figures() => new() {
        BookValue = 1_000m,
        AverageNetCashFlow = 150m,
        AverageDividends = 50m,
        AverageOwnerEarnings = 300m,
        LatestOwnerEarnings = 240m,
    };

    [Fact]
    public void Ordinary_IsTheLowestOfTheThreeValuesPerShare() {
        // min(3 × 1,000, 12.5 × 200, 12.5 × 240) ÷ 100 = 2,500 ÷ 100
        Assert.Equal(25m, MaxPrice.Ordinary(Figures(), Same, sharesOutstanding: 100, Rules));
    }

    [Fact]
    public void Ordinary_UsesTheLowerOfAverageAndLatestOwnerEarnings() {
        CompanyFigures figures = Figures() with { AverageNetCashFlow = 1_000m, LatestOwnerEarnings = 100m };

        Assert.Equal(12.5m, MaxPrice.Ordinary(figures, Same, sharesOutstanding: 100, Rules));
    }

    [Fact]
    public void Ordinary_IgnoresAMissingLatestOwnerEarnings() {
        CompanyFigures figures = Figures() with { AverageNetCashFlow = 1_000m, BookValue = 10_000m, LatestOwnerEarnings = null };

        Assert.Equal(37.5m, MaxPrice.Ordinary(figures, Same, sharesOutstanding: 100, Rules));
    }

    [Fact]
    public void Ordinary_FollowsTheTargetReturn() {
        Assert.Equal(20m, MaxPrice.Ordinary(Figures(), Same, sharesOutstanding: 100, Rules with { MaxPriceTargetReturnPct = 10m }));
    }

    [Fact]
    public void Ordinary_ConvertsIntoThePriceCurrency() {
        Conversion cad = Same with { ReportingToPriceRate = 1.4m };

        Assert.Equal(35m, MaxPrice.Ordinary(Figures(), cad, sharesOutstanding: 100, Rules));
    }

    [Fact]
    public void Ordinary_WithAMissingInput_IsNull() {
        Assert.Null(MaxPrice.Ordinary(Figures() with { BookValue = null }, Same, 100, Rules));
        Assert.Null(MaxPrice.Ordinary(Figures() with { AverageDividends = null }, Same, 100, Rules));
        Assert.Null(MaxPrice.Ordinary(Figures() with { AverageOwnerEarnings = null }, Same, 100, Rules));
        Assert.Null(MaxPrice.Ordinary(Figures(), Same with { ReportingToPriceRate = null }, 100, Rules));
        Assert.Null(MaxPrice.Ordinary(Figures(), Same, null, Rules));
        Assert.Null(MaxPrice.Ordinary(Figures(), Same, 0, Rules));
    }

    [Fact]
    public void Ordinary_WhenNotPositive_IsNull() {
        Assert.Null(MaxPrice.Ordinary(Figures() with { AverageOwnerEarnings = -1m }, Same, 100, Rules));
        Assert.Null(MaxPrice.Ordinary(Figures() with { BookValue = 0m }, Same, 100, Rules));
    }

    [Theory]
    [InlineData(15.0, 10.0, 50.0)]
    [InlineData(5.0, 10.0, -50.0)]
    [InlineData(null, 10.0, null)]
    [InlineData(15.0, null, null)]
    [InlineData(15.0, 0.0, null)]
    [InlineData(15.0, -2.0, null)]
    public void Upside_IsTheMaxPriceOverThePriceLessOne(double? maxPrice, double? price, double? expected) {
        Assert.Equal((decimal?)expected, MaxPrice.Upside((decimal?)maxPrice, (decimal?)price));
    }

    // --- financial ---

    private static CompanyFigures Bank(decimal? multiple, decimal? tangible, decimal? lower) => new() {
        Group = FinancialGroup.Bank,
        Financial = new FinancialFigures { BookMultiple = multiple, TangibleCommonEquity = tangible, LowerEarnings = lower },
    };

    [Fact]
    public void Financial_IsTheLowerOfTheMultipleOfTangibleEquityAndTheEarningsValue() {
        Assert.Equal(15m, MaxPrice.Financial(Bank(1.5m, 1_000m, 200m), Same, 100, Rules));     // min(1,500, 2,500) ÷ 100
        Assert.Equal(12.5m, MaxPrice.Financial(Bank(3m, 1_000m, 100m), Same, 100, Rules));     // min(3,000, 1,250) ÷ 100
    }

    [Fact]
    public void Financial_WithAMissingInputOrNoPositiveValue_IsNull() {
        Assert.Null(MaxPrice.Financial(Bank(null, 1_000m, 200m), Same, 100, Rules));
        Assert.Null(MaxPrice.Financial(Bank(1.5m, null, 200m), Same, 100, Rules));
        Assert.Null(MaxPrice.Financial(Bank(1.5m, 1_000m, null), Same, 100, Rules));
        Assert.Null(MaxPrice.Financial(Bank(0m, 1_000m, 200m), Same, 100, Rules));
        Assert.Null(MaxPrice.Financial(Bank(1.5m, 1_000m, 200m), Same with { ReportingToPriceRate = null }, 100, Rules));
        Assert.Null(MaxPrice.Financial(new CompanyFigures(), Same, 100, Rules));
    }
}
