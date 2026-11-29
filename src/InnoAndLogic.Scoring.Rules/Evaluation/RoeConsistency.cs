using System;
using InnoAndLogic.Scoring.Rules.Aggregation;
using InnoAndLogic.Scoring.Rules.Options;

namespace InnoAndLogic.Scoring.Rules.Evaluation;

/// <summary>Check 16's window (C-16), as the check judges it.</summary>
/// <param name="ConsideredYears">The newest ROE years the check looks at: Min(ROE years, <see cref="EvaluationRules.RoeConsistencyWindowYears"/>).</param>
/// <param name="RequiredYears">How many of them need ROE ≥ 10% to pass: Max(1, considered − (window − minimum years)).</param>
/// <param name="Available">False when the considered years are below <see cref="EvaluationRules.RoeConsistencyMinUsableYears"/>, so the check is N/A.</param>
public sealed record RoeConsistencyWindow(int ConsideredYears, int RequiredYears, bool Available);

/// <summary>Check 16's window, for consumers that show it beside the check.</summary>
public static class RoeConsistency {
    /// <summary>The window for a company with <paramref name="roeYears"/> years in <see cref="RoeResult.Years"/> of its ROE (OE).</summary>
    public static RoeConsistencyWindow Window(int roeYears, EvaluationRules rules) {
        ArgumentOutOfRangeException.ThrowIfNegative(roeYears);
        ArgumentNullException.ThrowIfNull(rules);
        int considered = int.Min(roeYears, rules.RoeConsistencyWindowYears);
        int allowedMisses = rules.RoeConsistencyWindowYears - rules.RoeConsistencyMinYears;
        int required = int.Max(1, considered - allowedMisses);
        return new RoeConsistencyWindow(considered, required, considered >= rules.RoeConsistencyMinUsableYears);
    }
}
