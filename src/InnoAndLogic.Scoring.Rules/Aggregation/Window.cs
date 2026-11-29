using System.Collections.Generic;
using InnoAndLogic.Scoring.Rules.Input;

namespace InnoAndLogic.Scoring.Rules.Aggregation;

/// <summary>The window of annual years every stage-1 figure reads (W-1, LLD 6.1).</summary>
internal static class Window {
    /// <summary>
    /// The newest <paramref name="windowYears"/> years that are valid for net cash flow or owner earnings, newest first.
    /// Its count is the history years (W-2). <paramref name="years"/> is newest first, as validated.
    /// </summary>
    internal static IReadOnlyList<AnnualYear> Select(IReadOnlyList<AnnualYear> years, int windowYears) {
        List<AnnualYear> window = new();
        foreach (AnnualYear year in years) {
            if (window.Count == windowYears)
                break;
            if (year.ValidForNetCashFlow || year.ValidForOwnerEarnings)
                window.Add(year);
        }
        return window;
    }
}
