namespace InnoAndLogic.Scoring.Rules.Adapters;

/// <summary>
/// V5's net income to common (FI-1) reconciled against EPS × shares and the cash-flow statement's net income, as both
/// adapters did before v1.2.0. The tolerances and the tie rule are here; each adapter keeps its own candidate and inputs.
/// </summary>
public static class NetIncomeToCommon {
    /// <summary>The candidate agrees with EPS × shares within this share of the larger magnitude.</summary>
    private const decimal EpsTolerance = 0.15m;

    /// <summary>Without a cash-flow net income to break the tie, the candidate may be this far from EPS × shares.</summary>
    private const decimal EpsToleranceWithoutCashFlowNetIncome = 0.25m;

    /// <summary>The figure kept must be within this share of the cash-flow net income.</summary>
    private const decimal CashFlowNetIncomeTolerance = 0.5m;

    /// <summary>
    /// The year's net income to common, or null when the figures can't be reconciled. With EPS × shares: the candidate
    /// when within 15% of it; else, with a cash-flow net income, whichever of the two is closer to it (the candidate on a
    /// tie) when within 50% of it; else, without one, the candidate when within 25% of EPS × shares. Without EPS × shares:
    /// the candidate, unless a cash-flow net income is over 50% off it. "Within x" is |a − b| ≤ x × max(|a|, |b|).
    /// </summary>
    /// <param name="candidate">The adapter's net income to common: its tag, or net income less preferred dividends.</param>
    /// <param name="epsTimesShares">EPS × the matching share count; null when either is missing or the count is 0.</param>
    /// <param name="cashFlowNetIncome">The cash-flow statement's net income; null or 0 = none.</param>
    public static decimal? Reconcile(decimal candidate, decimal? epsTimesShares, decimal? cashFlowNetIncome) {
        decimal? cashFlow = cashFlowNetIncome == 0m ? null : cashFlowNetIncome;

        if (epsTimesShares is not decimal byEps)
            return cashFlow is decimal noEpsCashFlow && !IsWithin(candidate, noEpsCashFlow, CashFlowNetIncomeTolerance) ? null : candidate;
        if (IsWithin(candidate, byEps, EpsTolerance))
            return candidate;
        if (cashFlow is not decimal reference)
            return IsWithin(candidate, byEps, EpsToleranceWithoutCashFlowNetIncome) ? candidate : null;

        decimal closer = decimal.Abs(candidate - reference) <= decimal.Abs(byEps - reference) ? candidate : byEps;
        return IsWithin(closer, reference, CashFlowNetIncomeTolerance) ? closer : null;
    }

    /// <summary>|a − b| ≤ <paramref name="tolerance"/> × max(|a|, |b|); true when both are 0.</summary>
    private static bool IsWithin(decimal a, decimal b, decimal tolerance) =>
        decimal.Abs(a - b) <= tolerance * decimal.Max(decimal.Abs(a), decimal.Abs(b));
}
