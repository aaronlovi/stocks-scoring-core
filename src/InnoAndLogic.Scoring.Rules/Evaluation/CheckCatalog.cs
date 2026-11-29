using System;
using System.Collections.Generic;
using System.Globalization;
using InnoAndLogic.Scoring.Rules.Aggregation;
using InnoAndLogic.Scoring.Rules.Common;
using InnoAndLogic.Scoring.Rules.Options;

namespace InnoAndLogic.Scoring.Rules.Evaluation;

/// <summary>One check of a scorecard, as the catalog describes it.</summary>
/// <param name="Number">The check's number on its scorecard, 1 to 16 (W-11).</param>
/// <param name="Name">The name <see cref="CheckResult.Name"/> carries.</param>
/// <param name="Threshold">
/// The pass condition, as <see cref="CheckResult.Threshold"/> shows it for a US-dollar price and a full window. A result
/// can differ in three checks: check 2 and F-2 show the floor in the price currency, check 16 and F-16 the company's own
/// years, and F-3 the company's book multiple (described here in words).
/// </param>
public sealed record CheckDefinition(int Number, string Name, string Threshold);

/// <summary>
/// Each scorecard's 16 checks by number, name and pass condition, for consumers that store only the check letters
/// (<see cref="ScoreEncoding"/>) and need to name a check. The tests hold it to what the evaluation produces.
/// </summary>
public static class CheckCatalog {
    /// <summary>The checks of <paramref name="scorecard"/>, numbered 1 to 16, with the thresholds <paramref name="rules"/> set.</summary>
    public static IReadOnlyList<CheckDefinition> For(Scorecard scorecard, EvaluationRules rules) {
        ArgumentNullException.ThrowIfNull(rules);
        return scorecard switch {
            Scorecard.Ordinary => Ordinary(rules),
            Scorecard.Bank => Financial(FinancialGroup.Bank, rules),
            Scorecard.Lender => Financial(FinancialGroup.Lender, rules),
            Scorecard.Insurer => Financial(FinancialGroup.Insurer, rules),
            Scorecard.Investment => Financial(FinancialGroup.Investment, rules),
            _ => throw new ArgumentOutOfRangeException(nameof(scorecard), scorecard, "Not a scorecard."),
        };
    }

    private static List<CheckDefinition> Ordinary(EvaluationRules rules) {
        RoeConsistencyWindow window = RoeConsistency.Window(rules.RoeConsistencyWindowYears, rules);
        string consistency = string.Create(CultureInfo.InvariantCulture,
            $"≥ {window.RequiredYears} of {window.ConsideredYears} years ≥ 10%");
        return new List<CheckDefinition> {
            new(1, "Debt to equity", Checks.Threshold("< ", OrdinaryChecks.MaxDebtToEquity)),
            new(2, "Book value", Floor(rules)),
            new(3, "Price to book", Checks.Threshold("≤ ", OrdinaryChecks.MaxPriceToBook)),
            new(4, "Avg net cash flow", Checks.Threshold("> ", 0m)),
            new(5, "Avg owner earnings", Checks.Threshold("> ", 0m)),
            new(6, "Est. return CF big enough", Checks.Threshold("≥ ", rules.MaxPriceTargetReturnPct)),
            new(7, "Est. return OE big enough", Checks.Threshold("≥ ", rules.MaxPriceTargetReturnPct)),
            new(8, "Est. return CF not too big", Checks.Threshold("< ", OrdinaryChecks.MaxEstimatedReturnPct)),
            new(9, "Est. return OE not too big", Checks.Threshold("< ", OrdinaryChecks.MaxEstimatedReturnPct)),
            new(10, "Debt to book", Checks.Threshold("< ", OrdinaryChecks.MaxDebtToBook)),
            new(11, "Retained earnings positive", Checks.Threshold("> ", 0m)),
            new(12, "History long enough", Checks.Threshold("≥ ", OrdinaryChecks.MinHistoryYears)),
            new(13, "Retained earnings increased", Checks.Threshold("> ", 0m)),
            new(14, "ROE (CF)", Checks.Threshold("≥ ", Checks.MinRoePct)),
            new(15, "ROE (OE)", Checks.Threshold("≥ ", Checks.MinRoePct)),
            new(16, "ROE (OE) consistent", consistency),
        };
    }

    private static List<CheckDefinition> Financial(FinancialGroup group, EvaluationRules rules) {
        int years = FinancialAggregates.ConsistencyMaxYears;
        string consistency = string.Create(CultureInfo.InvariantCulture, $"≥ {int.Max(1, years - 1)} of {years} years");
        return new List<CheckDefinition> {
            new(1, "Capital", Checks.Threshold("≥ ", FinancialChecks.MinEquityToAssetsPct(group))),
            new(2, "Size", Floor(rules)),
            new(3, "Price", "≤ the book multiple"),
            new(4, "Earnings positive", Checks.Threshold("> ", 0m)),
            new(5, "Economic earnings positive", Checks.Threshold("> ", 0m)),
            new(6, "Return big enough", Checks.Threshold("> ", FinancialChecks.MinEarningsYieldPct)),
            new(7, "Return on lower earnings", Checks.Threshold("≥ ", rules.FinancialLowerEarningsYieldPct)),
            new(8, "Return not too big", Checks.Threshold("< ", FinancialChecks.MaxEarningsYieldPct)),
            new(9, "Payout", Checks.Threshold("≤ ", FinancialChecks.MaxPayout)),
            new(10, "Quality", Checks.Threshold("≥ ", FinancialChecks.MinQuality)),
            new(11, "Retained earnings positive", Checks.Threshold("> ", 0m)),
            new(12, "History long enough", Checks.Threshold("≥ ", OrdinaryChecks.MinHistoryYears)),
            new(13, "Growth", Checks.Threshold("≥ ", FinancialChecks.MinGrowth)),
            new(14, "ROE on NI", Checks.Threshold("≥ ", Checks.MinRoePct)),
            new(15, "ROE on economic earnings", Checks.Threshold("≥ ", Checks.MinRoePct)),
            new(16, "Consistency", consistency),
        };
    }

    private static string Floor(EvaluationRules rules) => Checks.Threshold("> ", rules.BookValueFloorUsd) + " USD";
}
