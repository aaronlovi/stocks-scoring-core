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
}
