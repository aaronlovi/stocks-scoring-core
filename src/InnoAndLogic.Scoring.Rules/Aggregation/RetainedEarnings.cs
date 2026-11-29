using System;
using System.Collections.Generic;
using InnoAndLogic.Scoring.Rules.Input;

namespace InnoAndLogic.Scoring.Rules.Aggregation;

/// <summary>The retained-earnings figures behind checks 11 and 13.</summary>
/// <param name="Adjusted">Current retained earnings plus the add-backs after the oldest window year; null without current retained earnings.</param>
/// <param name="Oldest">Retained earnings on the oldest window year's closing sheet, or estimated back from a later sheet when that year has no sheet; null otherwise.</param>
/// <param name="OldestEstimated">True when <paramref name="Oldest"/> is an estimate: the adapter's, or the core's back-estimate.</param>
/// <param name="CurrentEstimated">True when the latest balance sheet's retained earnings are the adapter's estimate.</param>
internal sealed record RetainedEarningsFigures(decimal? Adjusted, decimal? Oldest, bool OldestEstimated, bool CurrentEstimated);

/// <summary>Oldest and adjusted retained earnings (W-1 as amended by O-11, LLD 6.6).</summary>
internal static class RetainedEarnings {
    /// <summary>
    /// The oldest from the oldest window year's closing sheet, or, when that year has no annual sheet, estimated back
    /// from the nearest later one (<see cref="EstimateBack"/>); adjusted = the latest sheet's retained earnings plus
    /// (dividends − net common − net preferred issuance) over the window years after the oldest, up to the latest sheet.
    /// </summary>
    /// <param name="window">The window years, newest first.</param>
    /// <param name="years">Every annual year of the input, newest first; the back-estimate reads their net income and dividends.</param>
    /// <param name="annualSheets">The annual balance sheets, newest first.</param>
    /// <param name="latestSheet">The latest balance sheet.</param>
    internal static RetainedEarningsFigures Compute(
        IReadOnlyList<AnnualYear> window, IReadOnlyList<AnnualYear> years, IReadOnlyList<BalanceSheet> annualSheets, BalanceSheet latestSheet) {
        decimal? oldest = null;
        bool oldestEstimated = false;
        decimal addBacks = 0m;

        if (window.Count > 0) {
            AnnualYear oldestYear = window[window.Count - 1];
            BalanceSheet? oldestSheet = AnnualSheets.Closing(oldestYear.YearEnd, annualSheets);
            if (oldestSheet is not null) {
                oldest = oldestSheet.RetainedEarnings;
                oldestEstimated = oldest is not null && oldestSheet.RetainedEarningsEstimated;
            } else {
                oldest = EstimateBack(oldestYear.YearEnd, years, annualSheets);
                oldestEstimated = oldest is not null;
            }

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

    /// <summary>
    /// W-1 (Aaron 2026-11-29, tsx T10): retained earnings at <paramref name="yearEnd"/> estimated back from the nearest
    /// later annual sheet that has them, less (net income − dividends) of every annual year after
    /// <paramref name="yearEnd"/> up to that sheet's date; null without such a sheet or when one of those years has no net income.
    /// </summary>
    private static decimal? EstimateBack(DateOnly yearEnd, IReadOnlyList<AnnualYear> years, IReadOnlyList<BalanceSheet> annualSheetsNewestFirst) {
        BalanceSheet? anchor = null;
        for (int i = annualSheetsNewestFirst.Count - 1; i >= 0; i--) {
            BalanceSheet sheet = annualSheetsNewestFirst[i];
            if (sheet.ReportDate > yearEnd && sheet.RetainedEarnings is not null) {
                anchor = sheet;
                break;
            }
        }
        if (anchor?.RetainedEarnings is not decimal anchorRetainedEarnings)
            return null;

        decimal estimate = anchorRetainedEarnings;
        foreach (AnnualYear year in years) {
            if (year.YearEnd <= yearEnd || year.YearEnd > anchor.ReportDate)
                continue;
            if (year.NetIncome is not decimal netIncome)
                return null;
            estimate -= netIncome - year.DividendsPaid;
        }
        return estimate;
    }
}
