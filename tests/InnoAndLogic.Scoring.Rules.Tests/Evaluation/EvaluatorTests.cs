using System;
using InnoAndLogic.Scoring.Rules.Aggregation;
using InnoAndLogic.Scoring.Rules.Common;
using InnoAndLogic.Scoring.Rules.Evaluation;
using InnoAndLogic.Scoring.Rules.Input;
using InnoAndLogic.Scoring.Rules.Options;
using Xunit;
using static InnoAndLogic.Scoring.Rules.Tests.Support.TestInputs;

namespace InnoAndLogic.Scoring.Rules.Tests.Evaluation;

public class EvaluatorTests {
    private static readonly EvaluationRules Rules = new();

    private static CompanyFigures Ordinary() =>
        Aggregator.Aggregate(Company("2025-12-31", "2024-12-31", "2023-12-31", "2022-12-31", "2021-12-31"), new AggregationRules()).Value!;

    [Fact]
    public void Evaluate_ScoresTheOrdinaryScorecard() {
        Result<ScoreResult> result = Evaluator.Evaluate(Ordinary(), Market(price: 10m, shares: 100), Rules);

        Assert.True(result.IsSuccess);
        ScoreResult score = result.Value!;
        Assert.Equal(Scorecard.Ordinary, score.Scorecard);
        Assert.Equal(16, score.Checks.Count);
        Assert.Equal(16, score.ComputableChecks + score.NotAvailableChecks);
        Assert.Equal(1_000m, score.MarketCap);
        Assert.Equal(0.25m, score.DebtToEquity);
        Assert.Equal(1m, score.PriceToBook);
        Assert.Equal(0.25m, score.DebtToBook);
        Assert.Equal(3m, score.EstimatedReturnCashFlow);           // 100 × (10 + 20) ÷ 1,000
        Assert.Equal(10.1m, score.EstimatedReturnOwnerEarnings);   // 100 × 101 ÷ 1,000
        Assert.Equal("USD", score.DisplayCurrency);
        Assert.False(score.FxMissing);
        Assert.Null(score.ReportingToPriceUsed);
    }

    [Fact]
    public void Evaluate_CountsPassesComputableAndNotAvailable() {
        CompanyFigures figures = Ordinary() with { AdjustedRetainedEarnings = null, OldestRetainedEarnings = null };

        ScoreResult score = Evaluator.Evaluate(figures, Market(price: 10m, shares: 100), Rules).Value!;

        int passes = 0;
        int notAvailable = 0;
        foreach (CheckResult check in score.Checks) {
            if (check.Outcome == CheckOutcome.Pass)
                passes++;
            if (check.Outcome == CheckOutcome.NotAvailable)
                notAvailable++;
        }
        Assert.Equal(passes, score.Score);
        Assert.Equal(notAvailable, score.NotAvailableChecks);
        Assert.Equal(16 - notAvailable, score.ComputableChecks);
        Assert.Equal(2, score.NotAvailableChecks);
    }

    [Fact]
    public void Evaluate_ConvertsTheDisplayFiguresWithARate() {
        CompanyFigures figures = Ordinary() with { ReportingCurrency = "CAD" };
        FxConversion rate = Rate(0.72m, "2026-10-30");
        MarketInput market = Market(price: 10m, shares: 100) with { ReportingToPrice = rate };

        ScoreResult score = Evaluator.Evaluate(figures, market, Rules).Value!;

        Assert.Equal("USD", score.DisplayCurrency);
        Assert.Equal("USD", score.DisplayFigures.ReportingCurrency);
        Assert.Equal(720m, score.DisplayFigures.Equity);
        Assert.Same(rate, score.ReportingToPriceUsed);
        Assert.False(score.FxMissing);
    }

    [Fact]
    public void Evaluate_WithoutARate_ShowsUnconvertedFiguresAndFlagsIt() {
        CompanyFigures figures = Ordinary() with { ReportingCurrency = "CAD" };

        ScoreResult score = Evaluator.Evaluate(figures, Market(price: 10m, shares: 100), Rules).Value!;

        Assert.True(score.FxMissing);
        Assert.Equal("CAD", score.DisplayCurrency);
        Assert.Equal(1_000m, score.DisplayFigures.Equity);
        Assert.Null(score.MaxPrice);
        Assert.Null(score.PercentageUpside);
        Assert.Equal(CheckOutcome.NotAvailable, score.Checks[2].Outcome);
        Assert.Equal(CheckOutcome.Pass, score.Checks[0].Outcome);
    }

    [Fact]
    public void Evaluate_WithAnOverride_LabelsTheUnconvertedFiguresWithIt() {
        MarketInput market = Market(price: 10m, shares: 100) with { ReportingCurrencyOverride = "EUR" };

        ScoreResult score = Evaluator.Evaluate(Ordinary(), market, Rules).Value!;

        Assert.True(score.FxMissing);
        Assert.Equal("EUR", score.DisplayCurrency);
        Assert.Equal("EUR", score.DisplayFigures.ReportingCurrency);
    }

    [Fact]
    public void Evaluate_ComputesTheMaxPriceAndUpside() {
        ScoreResult score = Evaluator.Evaluate(Ordinary(), Market(price: 10m, shares: 100), Rules).Value!;

        // min(3 × 1,000, 12.5 × 30, 12.5 × 101) ÷ 100 = 3.75
        Assert.Equal(3.75m, score.MaxPrice);
        Assert.Equal(-62.5m, score.PercentageUpside);
    }

    [Theory]
    [InlineData("2025-05-28", false)]   // 18 months before 2026-11-28
    [InlineData("2025-05-27", true)]
    public void Evaluate_FlagsAStaleNewestReport(string newestReportDate, bool expected) {
        CompanyFigures figures = Ordinary() with { NewestReportDate = Date(newestReportDate) };

        Assert.Equal(expected, Evaluator.Evaluate(figures, Market(), Rules).Value!.IsStale);
    }

    [Fact]
    public void Evaluate_WithoutANewestReportDate_IsNotStale() {
        Assert.False(Evaluator.Evaluate(Ordinary() with { NewestReportDate = null }, Market(), Rules).Value!.IsStale);
    }

    [Fact]
    public void Evaluate_WithAnUnknownFiguresVersion_Fails() {
        Result<ScoreResult> result = Evaluator.Evaluate(Ordinary() with { Version = 99 }, Market(), Rules);

        Assert.Equal(ErrorCodes.UnknownFiguresVersion, result.ErrorCode);
    }

    [Fact]
    public void Evaluate_WithInvalidRules_Fails() {
        Assert.Equal(ErrorCodes.InvalidOptions, Evaluator.Evaluate(Ordinary(), Market(), Rules with { StaleReportMonths = 0 }).ErrorCode);
    }

    [Fact]
    public void Evaluate_WithAnInvalidMarket_Fails() {
        Assert.Equal(ErrorCodes.InvalidInput, Evaluator.Evaluate(Ordinary(), Market() with { PriceCurrency = "us" }, Rules).ErrorCode);
    }

    [Fact]
    public void Evaluate_WithNullArguments_Throws() {
        Assert.Throws<ArgumentNullException>(() => Evaluator.Evaluate(null!, Market(), Rules));
        Assert.Throws<ArgumentNullException>(() => Evaluator.Evaluate(Ordinary(), null!, Rules));
        Assert.Throws<ArgumentNullException>(() => Evaluator.Evaluate(Ordinary(), Market(), null!));
    }

    [Fact]
    public void Evaluate_EncodesTheResult() {
        ScoreResult score = Evaluator.Evaluate(Ordinary(), Market(price: 10m, shares: 100), Rules).Value!;

        string encoded = ScoreEncoding.Encode(score);

        Assert.Equal(17, encoded.Length);
        Assert.Equal('O', encoded[0]);
    }

    [Theory]
    [InlineData(FinancialGroup.Bank, Scorecard.Bank, 'B')]
    [InlineData(FinancialGroup.Lender, Scorecard.Lender, 'L')]
    [InlineData(FinancialGroup.Insurer, Scorecard.Insurer, 'I')]
    [InlineData(FinancialGroup.Investment, Scorecard.Investment, 'V')]
    public void Evaluate_ScoresAFinancialGroupOnItsScorecard(FinancialGroup group, Scorecard expected, char letter) {
        CompanyInput input = Bank("2025-12-31", "2024-12-31", "2023-12-31", "2022-12-31") with { Group = group };
        CompanyFigures figures = Aggregator.Aggregate(input, new AggregationRules()).Value!;

        ScoreResult score = Evaluator.Evaluate(figures, Market(price: 10m, shares: 100), Rules).Value!;

        Assert.Equal(expected, score.Scorecard);
        Assert.Equal(16, score.Checks.Count);
        Assert.Equal("Capital", score.Checks[0].Name);
        Assert.Equal(1_000m, score.MarketCap);
        Assert.NotNull(score.DebtToEquity);
        Assert.NotNull(score.PriceToBook);
        Assert.Null(score.DebtToBook);
        Assert.Null(score.EstimatedReturnCashFlow);
        Assert.Null(score.EstimatedReturnOwnerEarnings);
        Assert.NotNull(score.DisplayFigures.Financial);
        Assert.Equal(letter, ScoreEncoding.Encode(score)[0]);
    }

    [Fact]
    public void Evaluate_UsesTheFinancialMaxPrice() {
        CompanyFigures figures = Aggregator.Aggregate(Bank("2025-12-31", "2024-12-31", "2023-12-31", "2022-12-31"), new AggregationRules()).Value!;
        figures = figures with { Financial = figures.Financial! with { BookMultiple = 1m } };

        ScoreResult score = Evaluator.Evaluate(figures, Market(price: 10m, shares: 100), Rules).Value!;

        // min(1 × TCE 1,000, 12.5 × lower earnings 20) ÷ 100
        Assert.Equal(2.5m, score.MaxPrice);
    }
}
