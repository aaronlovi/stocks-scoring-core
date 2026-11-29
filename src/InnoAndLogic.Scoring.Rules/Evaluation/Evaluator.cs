using System;
using System.Collections.Generic;
using InnoAndLogic.Scoring.Rules.Aggregation;
using InnoAndLogic.Scoring.Rules.Common;
using InnoAndLogic.Scoring.Rules.Input;
using InnoAndLogic.Scoring.Rules.Options;

namespace InnoAndLogic.Scoring.Rules.Evaluation;

/// <summary>Stage 2: stored figures and a price to a <see cref="ScoreResult"/> (LLD 7).</summary>
public static class Evaluator {
    /// <summary>
    /// Fails only on an unknown figures version (<see cref="ErrorCodes.UnknownFiguresVersion"/>), invalid rules
    /// (<see cref="ErrorCodes.InvalidOptions"/>) or an invalid market input (<see cref="ErrorCodes.InvalidInput"/>).
    /// </summary>
    public static Result<ScoreResult> Evaluate(CompanyFigures figures, MarketInput market, EvaluationRules rules) {
        ArgumentNullException.ThrowIfNull(figures);
        ArgumentNullException.ThrowIfNull(market);
        ArgumentNullException.ThrowIfNull(rules);

        if (figures.Version != CompanyFigures.CurrentVersion)
            return Result<ScoreResult>.Failure(ErrorCodes.UnknownFiguresVersion,
                $"figures version {figures.Version}; this package reads version {CompanyFigures.CurrentVersion}");
        Result rulesResult = rules.Validate();
        if (rulesResult.IsFailure)
            return Result<ScoreResult>.Failure(rulesResult.ErrorCode, rulesResult.ErrorMessage);
        Result marketResult = InputValidator.Validate(market);
        if (marketResult.IsFailure)
            return Result<ScoreResult>.Failure(marketResult.ErrorCode, marketResult.ErrorMessage);
        Conversion conversion = Conversion.Resolve(figures, market, rules);
        decimal? marketCap = Conversion.MarketCap(market);

        if (figures.Group == FinancialGroup.None) {
            IReadOnlyList<CheckResult> ordinaryChecks = OrdinaryChecks.Evaluate(figures, conversion, marketCap, rules);
            return Result<ScoreResult>.Success(Assemble(
                Scorecard.Ordinary, ordinaryChecks, figures, market, conversion, marketCap,
                MaxPrice.Ordinary(figures, conversion, market.SharesOutstanding, rules), rules,
                debtToBook: FigureOf(ordinaryChecks, 10),
                estimatedReturnCashFlow: FigureOf(ordinaryChecks, 6),
                estimatedReturnOwnerEarnings: FigureOf(ordinaryChecks, 7)));
        }

        // A financial scorecard: the ordinary debt-to-book and estimated-return columns stay null (LLD 7.5).
        IReadOnlyList<CheckResult> financialChecks = FinancialChecks.Evaluate(figures, conversion, marketCap, rules);
        return Result<ScoreResult>.Success(Assemble(
            ScorecardOf(figures.Group), financialChecks, figures, market, conversion, marketCap,
            MaxPrice.Financial(figures, conversion, market.SharesOutstanding, rules), rules,
            debtToBook: null, estimatedReturnCashFlow: null, estimatedReturnOwnerEarnings: null));
    }

    /// <summary>The scorecard of a financial group.</summary>
    internal static Scorecard ScorecardOf(FinancialGroup group) => group switch {
        FinancialGroup.None => Scorecard.Ordinary,
        FinancialGroup.Bank => Scorecard.Bank,
        FinancialGroup.Lender => Scorecard.Lender,
        FinancialGroup.Insurer => Scorecard.Insurer,
        FinancialGroup.Investment => Scorecard.Investment,
        _ => throw new ArgumentOutOfRangeException(nameof(group), group, "Unknown financial group."),
    };

    /// <summary>The figure of the check numbered <paramref name="number"/>.</summary>
    private static decimal? FigureOf(IReadOnlyList<CheckResult> checks, int number) {
        foreach (CheckResult check in checks) {
            if (check.Number == number)
                return check.Figure;
        }
        throw new ArgumentOutOfRangeException(nameof(number), number, "No check with that number.");
    }

    private static ScoreResult Assemble(
        Scorecard scorecard, IReadOnlyList<CheckResult> checks, CompanyFigures figures, MarketInput market,
        Conversion conversion, decimal? marketCap, decimal? maxPrice, EvaluationRules rules,
        decimal? debtToBook, decimal? estimatedReturnCashFlow, decimal? estimatedReturnOwnerEarnings) {
        int passes = 0;
        int notAvailable = 0;
        foreach (CheckResult check in checks) {
            if (check.Outcome == CheckOutcome.Pass)
                passes++;
            else if (check.Outcome == CheckOutcome.NotAvailable)
                notAvailable++;
        }

        bool converted = conversion.ReportingToPriceRate is decimal;
        CompanyFigures displayFigures = conversion.ReportingToPriceRate is decimal rate
            ? Conversion.Scale(figures, rate, conversion.PriceCurrency)
            : Conversion.Scale(figures, 1m, conversion.ReportingCurrency);
        bool isStale = figures.NewestReportDate is DateOnly newestReport
            && newestReport < market.ScoringDate.AddMonths(-rules.StaleReportMonths);

        return new ScoreResult(
            Scorecard: scorecard,
            Checks: checks,
            Score: passes,
            ComputableChecks: checks.Count - notAvailable,
            NotAvailableChecks: notAvailable,
            MarketCap: marketCap,
            DebtToEquity: Checks.Ratio(figures.TotalDebt, figures.Equity),
            PriceToBook: Checks.Ratio(marketCap, figures.BookValue * conversion.ReportingToPriceRate),
            DebtToBook: debtToBook,
            EstimatedReturnCashFlow: estimatedReturnCashFlow,
            EstimatedReturnOwnerEarnings: estimatedReturnOwnerEarnings,
            MaxPrice: maxPrice,
            PercentageUpside: MaxPrice.Upside(maxPrice, market.PricePerShare),
            IsStale: isStale,
            FxMissing: conversion.FxMissing,
            ReportingToPriceUsed: conversion.ReportingToPriceUsed,
            UsdToPriceUsed: conversion.UsdToPriceUsed,
            DisplayFigures: displayFigures,
            DisplayCurrency: converted ? conversion.PriceCurrency : conversion.ReportingCurrency);
    }
}
