using System;
using System.Collections.Generic;
using InnoAndLogic.Scoring.Rules.Input;

namespace InnoAndLogic.Scoring.Rules.Aggregation;

/// <summary>The newest passed year's figures (W-5, LLD 6.4 and 6.6).</summary>
/// <param name="LatestOwnerEarnings">The newest year's owner earnings; null when it has none, isn't in the window, or the newest report is too old.</param>
/// <param name="LatestNetCashFlow">The newest year's net cash flow; null on the same terms.</param>
/// <param name="LatestDividendsPaid">The newest year's dividends, for display, valid or not; null = no years.</param>
/// <param name="NewestYearEnd">The newest passed year's end; null = no years.</param>
/// <param name="NewestYearCounts">True when the newest passed year is a window year and the newest report isn't too old (banks' and lenders' latest NI, Q-24).</param>
internal sealed record LatestYearFigures(
    decimal? LatestOwnerEarnings,
    decimal? LatestNetCashFlow,
    decimal? LatestDividendsPaid,
    DateOnly? NewestYearEnd,
    bool NewestYearCounts);

internal static class LatestYear {
    /// <summary>
    /// The figures of the newest entry in <paramref name="years"/>, valid or not: an invalid newest year gives null
    /// figures, never a step back to an older one. Both figures are null when the newest report is more than
    /// <paramref name="maxAgeDays"/> days after that year's end.
    /// </summary>
    internal static LatestYearFigures Compute(
        IReadOnlyList<AnnualYear> years, IReadOnlyList<WindowYear> windowYears, DateOnly? newestReportDate, int maxAgeDays) {
        if (years.Count == 0)
            return new LatestYearFigures(null, null, null, null, false);

        AnnualYear newest = years[0];
        bool tooOld = newestReportDate is DateOnly reportDate && reportDate.DayNumber - newest.YearEnd.DayNumber > maxAgeDays;
        bool newestInWindow = windowYears.Count > 0 && windowYears[0].Input.YearEnd == newest.YearEnd;
        bool newestYearCounts = !tooOld && newestInWindow;
        YearFigures? newestFigures = newestYearCounts ? windowYears[0].Figures : null;

        return new LatestYearFigures(
            LatestOwnerEarnings: newestFigures?.OwnerEarnings,
            LatestNetCashFlow: newestFigures?.NetCashFlow,
            LatestDividendsPaid: newest.DividendsPaid,
            NewestYearEnd: newest.YearEnd,
            NewestYearCounts: newestYearCounts);
    }
}
