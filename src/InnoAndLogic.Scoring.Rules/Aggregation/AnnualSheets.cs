using System;
using System.Collections.Generic;
using InnoAndLogic.Scoring.Rules.Input;
using InnoAndLogic.Scoring.Rules.Options;

namespace InnoAndLogic.Scoring.Rules.Aggregation;

/// <summary>Finding a year's closing and opening sheets among the annual balance sheets (W-3, LLD 6.5).</summary>
internal static class AnnualSheets {
    /// <summary>The sheet dated on <paramref name="yearEnd"/>; null = none.</summary>
    internal static BalanceSheet? Closing(DateOnly yearEnd, IReadOnlyList<BalanceSheet> annualSheets) {
        foreach (BalanceSheet sheet in annualSheets) {
            if (sheet.ReportDate == yearEnd)
                return sheet;
        }
        return null;
    }

    /// <summary>
    /// The newest sheet at least <see cref="AggregationRules.OpeningMinDays"/> before <paramref name="yearEnd"/>, when it
    /// is at most <see cref="AggregationRules.OpeningMaxDays"/> before; null otherwise. Its equity may be null.
    /// </summary>
    internal static BalanceSheet? Opening(DateOnly yearEnd, IReadOnlyList<BalanceSheet> annualSheetsNewestFirst, AggregationRules rules) {
        foreach (BalanceSheet sheet in annualSheetsNewestFirst) {
            int daysBefore = yearEnd.DayNumber - sheet.ReportDate.DayNumber;
            if (daysBefore >= rules.OpeningMinDays)
                return daysBefore <= rules.OpeningMaxDays ? sheet : null;
        }
        return null;
    }
}
