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
        int index = OpeningIndex(yearEnd, annualSheetsNewestFirst, rules);
        return index < 0 ? null : annualSheetsNewestFirst[index];
    }

    /// <summary>The position of <see cref="Opening"/>'s sheet in <paramref name="annualSheetsNewestFirst"/>; -1 = none.</summary>
    internal static int OpeningIndex(DateOnly yearEnd, IReadOnlyList<BalanceSheet> annualSheetsNewestFirst, AggregationRules rules) {
        for (int i = 0; i < annualSheetsNewestFirst.Count; i++) {
            int daysBefore = yearEnd.DayNumber - annualSheetsNewestFirst[i].ReportDate.DayNumber;
            if (daysBefore >= rules.OpeningMinDays)
                return daysBefore <= rules.OpeningMaxDays ? i : -1;
        }
        return -1;
    }

    /// <summary>
    /// The preferred value on the newest annual sheet, 0 when it isn't reported or there is no annual sheet: what book
    /// value (Q-33) and tangible common equity take out of equity.
    /// </summary>
    internal static decimal NewestAnnualPreferred(IReadOnlyList<BalanceSheet> annualSheetsNewestFirst) =>
        annualSheetsNewestFirst.Count > 0 ? annualSheetsNewestFirst[0].PreferredValue ?? 0m : 0m;
}
