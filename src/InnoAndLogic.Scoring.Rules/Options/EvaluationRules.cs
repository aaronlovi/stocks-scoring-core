using System;
using InnoAndLogic.Scoring.Rules.Common;

namespace InnoAndLogic.Scoring.Rules.Options;

/// <summary>Settings for stage 2 (Evaluate). Consumers bind them from configuration and pass them in.</summary>
public sealed record EvaluationRules {
    /// <summary>Q-10: the minimum book value, in US dollars.</summary>
    public decimal BookValueFloorUsd { get; init; } = 150_000_000m;

    /// <summary>Q-2: the estimated return, in percent, that the max price is set for.</summary>
    public decimal MaxPriceTargetReturnPct { get; init; } = 8m;

    /// <summary>C-16: how many of the most recent usable ROE years check 16 looks at.</summary>
    public int RoeConsistencyWindowYears { get; init; } = 5;

    /// <summary>C-16: the number of years in the window whose ROE must pass.</summary>
    public int RoeConsistencyMinYears { get; init; } = 4;

    /// <summary>C-16: with fewer usable years than the window, check 16 needs at least this many, else it is N/A.</summary>
    public int RoeConsistencyMinUsableYears { get; init; } = 3;

    /// <summary>W-8: a company whose newest report is older than this many months is flagged stale.</summary>
    public int StaleReportMonths { get; init; } = 18;

    /// <summary>W-7: the rate's date may be at most this many days before the month-end target (holidays, weekends).</summary>
    public int MaxFxRateLagDays { get; init; } = 7;

    /// <summary>F-7: the lower earnings yield, in percent, for the financial scorecards.</summary>
    public decimal FinancialLowerEarningsYieldPct { get; init; } = 8m;

    /// <summary>Every setting in its range; else <see cref="ErrorCodes.InvalidOptions"/> naming the setting.</summary>
    public Result Validate() {
        if (BookValueFloorUsd < 0m)
            return Invalid($"{nameof(BookValueFloorUsd)} ({BookValueFloorUsd}) must be at least 0");
        if (!IsPercentInRange(MaxPriceTargetReturnPct))
            return Invalid($"{nameof(MaxPriceTargetReturnPct)} ({MaxPriceTargetReturnPct}) must be more than 0 and at most 100");
        if (RoeConsistencyWindowYears < 1)
            return Invalid($"{nameof(RoeConsistencyWindowYears)} ({RoeConsistencyWindowYears}) must be at least 1");
        if (RoeConsistencyMinYears < 1 || RoeConsistencyMinYears > RoeConsistencyWindowYears)
            return Invalid($"{nameof(RoeConsistencyMinYears)} ({RoeConsistencyMinYears}) must be between 1 and {nameof(RoeConsistencyWindowYears)} ({RoeConsistencyWindowYears})");
        if (RoeConsistencyMinUsableYears < 1 || RoeConsistencyMinUsableYears > RoeConsistencyWindowYears)
            return Invalid($"{nameof(RoeConsistencyMinUsableYears)} ({RoeConsistencyMinUsableYears}) must be between 1 and {nameof(RoeConsistencyWindowYears)} ({RoeConsistencyWindowYears})");
        if (StaleReportMonths < 1)
            return Invalid($"{nameof(StaleReportMonths)} ({StaleReportMonths}) must be at least 1");
        if (MaxFxRateLagDays < 0)
            return Invalid($"{nameof(MaxFxRateLagDays)} ({MaxFxRateLagDays}) must be at least 0");
        if (!IsPercentInRange(FinancialLowerEarningsYieldPct))
            return Invalid($"{nameof(FinancialLowerEarningsYieldPct)} ({FinancialLowerEarningsYieldPct}) must be more than 0 and at most 100");
        return Result.Success;
    }

    private static bool IsPercentInRange(decimal pct) => pct > 0m && pct <= 100m;

    /// <summary>Formats with the invariant culture, so a decimal setting reads the same in every locale.</summary>
    private static Result Invalid(FormattableString message) =>
        Result.Failure(ErrorCodes.InvalidOptions, FormattableString.Invariant(message));
}
