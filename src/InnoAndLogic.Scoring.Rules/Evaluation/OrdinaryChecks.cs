using System;
using System.Collections.Generic;
using System.Globalization;
using InnoAndLogic.Scoring.Rules.Aggregation;
using InnoAndLogic.Scoring.Rules.Common;
using InnoAndLogic.Scoring.Rules.Options;

namespace InnoAndLogic.Scoring.Rules.Evaluation;

/// <summary>
/// The ordinary scorecard's checks (LLD 7.2). Thresholds are constants (changing one is a major version), except checks
/// 6 and 7, which pass at the max price's target return so that 16/16 implies a price at or below the max price (Q-28).
/// </summary>
internal static class OrdinaryChecks {
    internal const decimal MaxDebtToEquity = 0.5m;
    internal const decimal MaxPriceToBook = 3m;
    internal const decimal MaxEstimatedReturnPct = 40m;
    internal const decimal MaxDebtToBook = 1m;
    internal const int MinHistoryYears = 4;
    internal const decimal MinRoePct = 10m;

    /// <summary>
    /// All 16 ordinary checks on unconverted <paramref name="figures"/>: amounts compared with the price or the floor are converted
    /// with r; ratios of two amounts and sign-only checks need no rate.
    /// </summary>
    internal static IReadOnlyList<CheckResult> Evaluate(CompanyFigures figures, Conversion conversion, decimal? marketCap, EvaluationRules rules) {
        decimal? r = conversion.ReportingToPriceRate;
        decimal? cashFlowEarnings = figures.AverageNetCashFlow + figures.AverageDividends;
        decimal? lowerOwnerEarnings = LowerOwnerEarnings(figures.AverageOwnerEarnings, figures.LatestOwnerEarnings);
        decimal? cashFlowReturn = ReturnPct(cashFlowEarnings, r, marketCap);
        decimal? ownerEarningsReturn = ReturnPct(lowerOwnerEarnings, r, marketCap);

        return new List<CheckResult> {
            RatioBelow(1, "Debt to equity", figures.TotalDebt, figures.Equity, MaxDebtToEquity),
            BookValue(figures, conversion, rules),
            PriceToBook(figures, r, marketCap),
            Positive(4, "Avg net cash flow", figures.AverageNetCashFlow),
            Positive(5, "Avg owner earnings", figures.AverageOwnerEarnings),
            AtLeast(6, "Est. return CF big enough", cashFlowReturn, rules.MaxPriceTargetReturnPct),
            AtLeast(7, "Est. return OE big enough", ownerEarningsReturn, rules.MaxPriceTargetReturnPct),
            Below(8, "Est. return CF not too big", cashFlowReturn, MaxEstimatedReturnPct),
            Below(9, "Est. return OE not too big", ReturnPct(figures.AverageOwnerEarnings, r, marketCap), MaxEstimatedReturnPct),
            RatioBelow(10, "Debt to book", figures.TotalDebt, figures.BookValue, MaxDebtToBook),
            Positive(11, "Retained earnings positive", figures.AdjustedRetainedEarnings),
            History(figures.HistoryYears),
            Positive(13, "Retained earnings increased", figures.AdjustedRetainedEarnings - figures.OldestRetainedEarnings),
            Roe(14, "ROE (CF)", figures.RoeCashFlow),
            Roe(15, "ROE (OE)", figures.RoeOwnerEarnings),
            RoeConsistency(figures.RoeOwnerEarnings, rules),
        };
    }

    /// <summary>100 × earnings × r ÷ market cap; null when an input is missing.</summary>
    internal static decimal? ReturnPct(decimal? earnings, decimal? r, decimal? marketCap) =>
        earnings is decimal amount && r is decimal rate && marketCap is decimal cap ? 100m * amount * rate / cap : null;

    /// <summary>numerator ÷ denominator; null without the denominator or when it is 0 (the ratio is shown when negative).</summary>
    internal static decimal? Ratio(decimal? numerator, decimal? denominator) =>
        denominator is decimal value && value != 0m ? numerator / value : null;

    /// <summary>A ratio check with the sign rule: N/A without the denominator, Fail when it is ≤ 0, else Pass below the limit.</summary>
    private static CheckResult RatioBelow(int number, string name, decimal numerator, decimal? denominator, decimal limit) {
        string threshold = Threshold("< ", limit);
        if (denominator is not decimal value)
            return new CheckResult(number, name, null, threshold, CheckOutcome.NotAvailable);
        decimal? ratio = Ratio(numerator, value);
        CheckOutcome outcome = value <= 0m ? CheckOutcome.Fail : (ratio < limit ? CheckOutcome.Pass : CheckOutcome.Fail);
        return new CheckResult(number, name, ratio, threshold, outcome);
    }

    /// <summary>Min(average, latest) owner earnings, the latest ignored when null (checks 7 and the max price); null without the average.</summary>
    internal static decimal? LowerOwnerEarnings(decimal? average, decimal? latest) {
        if (average is not decimal averageValue)
            return null;
        return latest is decimal latestValue ? decimal.Min(averageValue, latestValue) : averageValue;
    }

    private static CheckResult BookValue(CompanyFigures figures, Conversion conversion, EvaluationRules rules) {
        const int Number = 2;
        const string Name = "Book value";
        if (conversion.BookValueFloor is not decimal floor)
            return new CheckResult(Number, Name, null, Threshold("> ", rules.BookValueFloorUsd) + " USD", CheckOutcome.NotAvailable);
        string threshold = Threshold("> ", floor) + " " + conversion.PriceCurrency;
        decimal? converted = figures.BookValue * conversion.ReportingToPriceRate;
        if (converted is not decimal bookValue)
            return new CheckResult(Number, Name, null, threshold, CheckOutcome.NotAvailable);
        return new CheckResult(Number, Name, bookValue, threshold, bookValue > floor ? CheckOutcome.Pass : CheckOutcome.Fail);
    }

    private static CheckResult PriceToBook(CompanyFigures figures, decimal? r, decimal? marketCap) {
        const int Number = 3;
        const string Name = "Price to book";
        string threshold = Threshold("≤ ", MaxPriceToBook);
        if (marketCap is not decimal cap || figures.BookValue is not decimal bookValue || r is not decimal rate)
            return new CheckResult(Number, Name, null, threshold, CheckOutcome.NotAvailable);
        decimal? priceToBook = Ratio(cap, bookValue * rate);
        CheckOutcome outcome = bookValue <= 0m ? CheckOutcome.Fail : (priceToBook <= MaxPriceToBook ? CheckOutcome.Pass : CheckOutcome.Fail);
        return new CheckResult(Number, Name, priceToBook, threshold, outcome);
    }

    /// <summary>An ROE check: Fail on the sign rule (even without a value), else N/A without a value, else Pass at ≥ 10%.</summary>
    internal static CheckResult Roe(int number, string name, RoeResult roe) {
        string threshold = Threshold("≥ ", MinRoePct);
        if (roe.SignFail)
            return new CheckResult(number, name, roe.Value, threshold, CheckOutcome.Fail);
        return new CheckResult(number, name, roe.Value, threshold, Outcome(roe.Value, value => value >= MinRoePct));
    }

    /// <summary>
    /// Check 16 (C-16): among the newest m = Min(entering years, window) years, those with ROE ≥ 10% must number at
    /// least Max(1, m − (window − min)); N/A when m is below the usable minimum. A year with no Pct can't pass.
    /// </summary>
    private static CheckResult RoeConsistency(RoeResult roe, EvaluationRules rules) {
        const int Number = 16;
        const string Name = "ROE (OE) consistent";
        int usableYears = int.Min(roe.Years.Count, rules.RoeConsistencyWindowYears);
        if (usableYears < rules.RoeConsistencyMinUsableYears) {
            string notAvailable = string.Create(CultureInfo.InvariantCulture, $"≥ {rules.RoeConsistencyMinUsableYears} usable years");
            return new CheckResult(Number, Name, null, notAvailable, CheckOutcome.NotAvailable);
        }

        int passingYears = 0;
        for (int i = 0; i < usableYears; i++) {
            if (roe.Years[i].Pct >= MinRoePct)
                passingYears++;
        }
        int allowedMisses = rules.RoeConsistencyWindowYears - rules.RoeConsistencyMinYears;
        int requiredYears = int.Max(1, usableYears - allowedMisses);
        string threshold = string.Create(CultureInfo.InvariantCulture, $"≥ {requiredYears} of {usableYears} years ≥ 10%");
        return new CheckResult(Number, Name, passingYears, threshold, passingYears >= requiredYears ? CheckOutcome.Pass : CheckOutcome.Fail);
    }

    private static CheckResult History(int historyYears) =>
        new(12, "History long enough", historyYears, Threshold("≥ ", MinHistoryYears),
            historyYears >= MinHistoryYears ? CheckOutcome.Pass : CheckOutcome.Fail);

    internal static CheckResult Positive(int number, string name, decimal? figure) => Above(number, name, figure, 0m);

    internal static CheckResult Above(int number, string name, decimal? figure, decimal limit) =>
        new(number, name, figure, Threshold("> ", limit), Outcome(figure, value => value > limit));

    /// <summary>Pass at or above <paramref name="limit"/>: checks 6 and 7 use the max price's target return (Q-28).</summary>
    internal static CheckResult AtLeast(int number, string name, decimal? figure, decimal limit) =>
        new(number, name, figure, Threshold("≥ ", limit), Outcome(figure, value => value >= limit));

    internal static CheckResult Below(int number, string name, decimal? figure, decimal limit) =>
        new(number, name, figure, Threshold("< ", limit), Outcome(figure, value => value < limit));

    internal static CheckOutcome Outcome(decimal? figure, Func<decimal, bool> passes) =>
        figure is decimal value ? (passes(value) ? CheckOutcome.Pass : CheckOutcome.Fail) : CheckOutcome.NotAvailable;

    internal static string Threshold(string comparison, decimal limit) =>
        comparison + limit.ToString("0.##", CultureInfo.InvariantCulture);
}
