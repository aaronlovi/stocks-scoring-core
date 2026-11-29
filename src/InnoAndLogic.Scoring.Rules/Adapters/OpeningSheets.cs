using System;
using System.Collections.Generic;
using InnoAndLogic.Scoring.Rules.Aggregation;
using InnoAndLogic.Scoring.Rules.Input;
using InnoAndLogic.Scoring.Rules.Options;

namespace InnoAndLogic.Scoring.Rules.Adapters;

/// <summary>The core's opening-sheet rule (LLD 6.5, W-3), for an adapter guard that needs a year's opening sheet.</summary>
public static class OpeningSheets {
    /// <summary>
    /// The opening sheet of the year ending <paramref name="yearEnd"/>: the newest sheet at least
    /// <see cref="AggregationRules.OpeningMinDays"/> before it, when that sheet is at most
    /// <see cref="AggregationRules.OpeningMaxDays"/> before; null otherwise (an older sheet is never used instead).
    /// Its equity may be null.
    /// </summary>
    /// <param name="yearEnd">The year's end.</param>
    /// <param name="annualSheetsNewestFirst">The annual balance sheets, strictly newest first, as in <see cref="CompanyInput.AnnualBalanceSheets"/>.</param>
    /// <param name="rules">The aggregation rules whose day limits apply; pass the ones given to <see cref="Aggregator.Aggregate"/>.</param>
    public static BalanceSheet? Find(DateOnly yearEnd, IReadOnlyList<BalanceSheet> annualSheetsNewestFirst, AggregationRules rules) {
        ArgumentNullException.ThrowIfNull(annualSheetsNewestFirst);
        ArgumentNullException.ThrowIfNull(rules);
        return AnnualSheets.Opening(yearEnd, annualSheetsNewestFirst, rules);
    }

    /// <summary>
    /// The position in <paramref name="annualSheetsNewestFirst"/> of the sheet <see cref="Find"/> returns; -1 = none. For an
    /// adapter that reads the opening year's own data (a share count, say) by position.
    /// </summary>
    /// <param name="yearEnd">The year's end.</param>
    /// <param name="annualSheetsNewestFirst">The annual balance sheets, strictly newest first.</param>
    /// <param name="rules">The aggregation rules whose day limits apply.</param>
    public static int FindIndex(DateOnly yearEnd, IReadOnlyList<BalanceSheet> annualSheetsNewestFirst, AggregationRules rules) {
        ArgumentNullException.ThrowIfNull(annualSheetsNewestFirst);
        ArgumentNullException.ThrowIfNull(rules);
        return AnnualSheets.OpeningIndex(yearEnd, annualSheetsNewestFirst, rules);
    }
}
