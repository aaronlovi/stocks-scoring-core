using System.Collections.Generic;
using InnoAndLogic.Scoring.Rules.Input;

namespace InnoAndLogic.Scoring.Rules.Aggregation;

/// <summary>The retained-earnings figures behind checks 11 and 13.</summary>
/// <param name="Adjusted">Current retained earnings plus the add-backs after the oldest window year; null without current retained earnings.</param>
/// <param name="Oldest">Retained earnings on the oldest window year's closing sheet; null without that sheet or figure.</param>
/// <param name="OldestEstimated">True when <paramref name="Oldest"/> is the adapter's estimate.</param>
/// <param name="CurrentEstimated">True when the latest balance sheet's retained earnings are the adapter's estimate.</param>
internal sealed record RetainedEarningsFigures(decimal? Adjusted, decimal? Oldest, bool OldestEstimated, bool CurrentEstimated);

/// <summary>Oldest and adjusted retained earnings (W-1 as amended by O-11, LLD 6.6).</summary>
internal static class RetainedEarnings {
    /// <summary>
    /// The oldest from the oldest window year's closing sheet; adjusted = the latest sheet's retained earnings plus
    /// (dividends − net common − net preferred issuance) over the window years after the oldest, up to the latest sheet.
    /// </summary>
    internal static RetainedEarningsFigures Compute(
        IReadOnlyList<AnnualYear> window, IReadOnlyList<BalanceSheet> annualSheets, BalanceSheet latestSheet) {
        decimal? oldest = null;
        bool oldestEstimated = false;
        decimal addBacks = 0m;

        if (window.Count > 0) {
            AnnualYear oldestYear = window[window.Count - 1];
            BalanceSheet? oldestSheet = AnnualSheets.Closing(oldestYear.YearEnd, annualSheets);
            oldest = oldestSheet?.RetainedEarnings;
            oldestEstimated = oldest is not null && oldestSheet!.RetainedEarningsEstimated;

            foreach (AnnualYear year in window) {
                if (year.YearEnd > oldestYear.YearEnd && year.YearEnd <= latestSheet.ReportDate)
                    addBacks += year.DividendsPaid - year.NetCommonIssuance - year.NetPreferredIssuance;
            }
        }

        return new RetainedEarningsFigures(
            Adjusted: latestSheet.RetainedEarnings + addBacks,
            Oldest: oldest,
            OldestEstimated: oldestEstimated,
            CurrentEstimated: latestSheet.RetainedEarningsEstimated);
    }
}
