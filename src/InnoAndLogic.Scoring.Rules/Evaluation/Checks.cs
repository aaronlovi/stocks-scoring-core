using System;
using System.Globalization;
using InnoAndLogic.Scoring.Rules.Aggregation;
using InnoAndLogic.Scoring.Rules.Common;

namespace InnoAndLogic.Scoring.Rules.Evaluation;

/// <summary>The building blocks both scorecards' checks share (LLD 7.5's one-check evaluation).</summary>
internal static class Checks {
    /// <summary>The ROE checks' threshold, in percent: ordinary 14–16 and financial F-14, F-15 (≥, W-3).</summary>
    internal const decimal MinRoePct = 10m;

    /// <summary>100 × earnings × r ÷ market cap; null when an input is missing.</summary>
    internal static decimal? ReturnPct(decimal? earnings, decimal? r, decimal? marketCap) =>
        earnings is decimal amount && r is decimal rate && marketCap is decimal cap ? 100m * amount * rate / cap : null;

    /// <summary>numerator ÷ denominator; null without the denominator or when it is 0 (the ratio is shown when negative).</summary>
    internal static decimal? Ratio(decimal? numerator, decimal? denominator) =>
        denominator is decimal value && value != 0m ? numerator / value : null;

    /// <summary>An ROE check: Fail on the sign rule (even without a value), else N/A without a value, else Pass at ≥ 10%.</summary>
    internal static CheckResult Roe(int number, string name, RoeResult roe) {
        string threshold = Threshold("≥ ", MinRoePct);
        if (roe.SignFail)
            return new CheckResult(number, name, roe.Value, threshold, CheckOutcome.Fail);
        return new CheckResult(number, name, roe.Value, threshold, Outcome(roe.Value, value => value >= MinRoePct));
    }

    /// <summary>Pass above 0; N/A without the figure.</summary>
    internal static CheckResult Positive(int number, string name, decimal? figure) => Above(number, name, figure, 0m);

    /// <summary>Pass above <paramref name="limit"/>; N/A without the figure.</summary>
    internal static CheckResult Above(int number, string name, decimal? figure, decimal limit) =>
        new(number, name, figure, Threshold("> ", limit), Outcome(figure, value => value > limit));

    /// <summary>Pass at or above <paramref name="limit"/>: checks 6 and 7 use the max price's target return (Q-28).</summary>
    internal static CheckResult AtLeast(int number, string name, decimal? figure, decimal limit) =>
        new(number, name, figure, Threshold("≥ ", limit), Outcome(figure, value => value >= limit));

    /// <summary>Pass below <paramref name="limit"/>; N/A without the figure.</summary>
    internal static CheckResult Below(int number, string name, decimal? figure, decimal limit) =>
        new(number, name, figure, Threshold("< ", limit), Outcome(figure, value => value < limit));

    /// <summary>N/A without the figure, else Pass or Fail by <paramref name="passes"/>.</summary>
    internal static CheckOutcome Outcome(decimal? figure, Func<decimal, bool> passes) =>
        figure is decimal value ? (passes(value) ? CheckOutcome.Pass : CheckOutcome.Fail) : CheckOutcome.NotAvailable;

    /// <summary>The comparison and limit for display, such as "&lt; 0.5", in the invariant culture.</summary>
    internal static string Threshold(string comparison, decimal limit) =>
        comparison + limit.ToString("0.##", CultureInfo.InvariantCulture);
}
