using System;

namespace InnoAndLogic.Scoring.Rules.Common;

/// <summary>The month-end whose FX rate a scoring date uses (W-7 as amended by O-8). Shared by the FX reader and Evaluate.</summary>
public static class MonthEnd {
    /// <summary>
    /// The last day of the month before <paramref name="scoringDate"/>'s month, always strictly before the scoring date:
    /// on a month's last day that day's rate may not be published yet. 2026-11-28 → 2026-10-31; 2024-03-31 → 2024-02-29.
    /// </summary>
    public static DateOnly Target(DateOnly scoringDate) =>
        new DateOnly(scoringDate.Year, scoringDate.Month, 1).AddDays(-1);

    /// <summary>
    /// True when a rate dated <paramref name="rateDate"/> may be used for <paramref name="target"/>: on or before it, and at
    /// most <paramref name="maxLagDays"/> days earlier (W-7). The FX reader and Evaluate share this test.
    /// </summary>
    public static bool IsWithinLag(DateOnly rateDate, DateOnly target, int maxLagDays) =>
        rateDate <= target && target.DayNumber - rateDate.DayNumber <= maxLagDays;
}
