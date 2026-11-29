using System;
using System.Collections.Generic;
using InnoAndLogic.Scoring.Rules.Input;
using InnoAndLogic.Scoring.Rules.Options;

namespace InnoAndLogic.Scoring.Rules.Aggregation;

/// <summary>One entering year of an ROE.</summary>
/// <param name="YearEnd">The fiscal year's period end.</param>
/// <param name="Numerator">The year's earnings figure (NCF + dividends, or owner earnings).</param>
/// <param name="AverageEquity">The mean of opening and closing equity, or closing equity without an opening.</param>
/// <param name="Pct">100 × numerator ÷ average equity; null when average equity ≤ 0 (a year that can't pass).</param>
public sealed record RoeYear(DateOnly YearEnd, decimal Numerator, decimal AverageEquity, decimal? Pct);

/// <summary>A return on equity over the window years (W-3, LLD 6.5).</summary>
/// <param name="Value">100 × the numerator sum ÷ the equity sum; null with too few entering years or an equity sum of 0. Shown even with <paramref name="SignFail"/>.</param>
/// <param name="SignFail">True when the equity sum or any entering year's average equity is ≤ 0: the ROE checks fail.</param>
/// <param name="EnteringYears">The number of years with both a numerator and an average equity.</param>
/// <param name="SumNumerator">The sum of the entering years' numerators.</param>
/// <param name="SumAverageEquity">The sum of the entering years' average equity.</param>
/// <param name="Years">The entering years, newest first; filled even with too few of them (check 16 and the moat trend read it).</param>
public sealed record RoeResult(
    decimal? Value,
    bool SignFail,
    int EnteringYears,
    decimal SumNumerator,
    decimal SumAverageEquity,
    IReadOnlyList<RoeYear> Years) {
    public static readonly RoeResult Empty = new(null, false, 0, 0m, 0m, Array.Empty<RoeYear>());
}

/// <summary>A year that may enter an ROE.</summary>
/// <param name="YearEnd">The fiscal year's period end.</param>
/// <param name="Numerator">The year's earnings figure; null = the year doesn't enter.</param>
/// <param name="AverageEquity">The year's average equity; null = the year doesn't enter.</param>
internal sealed record RoeCandidate(DateOnly YearEnd, decimal? Numerator, decimal? AverageEquity);

/// <summary>The two ordinary ROEs.</summary>
/// <param name="CashFlow">ROE on net cash flow plus dividends (check 14).</param>
/// <param name="OwnerEarnings">ROE on owner earnings (checks 15 and 16).</param>
internal sealed record RoeResults(RoeResult CashFlow, RoeResult OwnerEarnings);

internal static class ReturnOnEquity {
    /// <summary>
    /// The cash-flow ROE (numerator NCF + dividends, years with NCF) and the owner-earnings ROE (numerator OE, years with
    /// OE), with each year's average equity computed once.
    /// </summary>
    internal static RoeResults ForWindow(IReadOnlyList<WindowYear> years, IReadOnlyList<BalanceSheet> annualSheets, AggregationRules rules) {
        List<RoeCandidate> cashFlowCandidates = new(years.Count);
        List<RoeCandidate> ownerEarningsCandidates = new(years.Count);
        foreach (WindowYear year in years) {
            decimal? averageEquity = AverageEquity(year.Input.YearEnd, annualSheets, rules);
            decimal? cashFlowNumerator = year.Figures.NetCashFlow + year.Input.DividendsPaid;
            cashFlowCandidates.Add(new RoeCandidate(year.Input.YearEnd, cashFlowNumerator, averageEquity));
            ownerEarningsCandidates.Add(new RoeCandidate(year.Input.YearEnd, year.Figures.OwnerEarnings, averageEquity));
        }
        return new RoeResults(
            CashFlow: Compute(cashFlowCandidates, rules.MinRoeYears),
            OwnerEarnings: Compute(ownerEarningsCandidates, rules.MinRoeYears));
    }

    /// <summary>
    /// (opening + closing) ÷ 2, or closing alone without a usable opening; null without closing equity. The closing sheet
    /// is dated on the year end. The opening is the newest sheet at least <see cref="AggregationRules.OpeningMinDays"/>
    /// before it, used only when at most <see cref="AggregationRules.OpeningMaxDays"/> before and with equity.
    /// </summary>
    internal static decimal? AverageEquity(DateOnly yearEnd, IReadOnlyList<BalanceSheet> annualSheetsNewestFirst, AggregationRules rules) {
        decimal? closingEquity = null;
        decimal? openingEquity = null;
        foreach (BalanceSheet sheet in annualSheetsNewestFirst) {
            int daysBefore = yearEnd.DayNumber - sheet.ReportDate.DayNumber;
            if (daysBefore == 0) {
                closingEquity = sheet.Equity;
            } else if (daysBefore >= rules.OpeningMinDays) {
                if (daysBefore <= rules.OpeningMaxDays)
                    openingEquity = sheet.Equity;
                break;
            }
        }

        if (closingEquity is not decimal closing)
            return null;
        return openingEquity is decimal opening ? (opening + closing) / 2m : closing;
    }

    /// <summary>The ROE over the candidates that have both figures; N/A (null, no sign fail) below <paramref name="minYears"/>.</summary>
    internal static RoeResult Compute(IReadOnlyList<RoeCandidate> candidates, int minYears) {
        List<RoeYear> enteringYears = new(candidates.Count);
        decimal sumNumerator = 0m;
        decimal sumAverageEquity = 0m;
        bool anyYearWithoutPositiveEquity = false;

        foreach (RoeCandidate candidate in candidates) {
            if (candidate.Numerator is not decimal numerator || candidate.AverageEquity is not decimal averageEquity)
                continue;
            sumNumerator += numerator;
            sumAverageEquity += averageEquity;
            bool positiveEquity = averageEquity > 0m;
            anyYearWithoutPositiveEquity |= !positiveEquity;
            decimal? pct = positiveEquity ? 100m * numerator / averageEquity : null;
            enteringYears.Add(new RoeYear(candidate.YearEnd, numerator, averageEquity, pct));
        }

        if (enteringYears.Count < minYears)
            return new RoeResult(null, false, enteringYears.Count, sumNumerator, sumAverageEquity, enteringYears);

        bool signFail = sumAverageEquity <= 0m || anyYearWithoutPositiveEquity;
        decimal? value = sumAverageEquity != 0m ? 100m * sumNumerator / sumAverageEquity : null;
        return new RoeResult(value, signFail, enteringYears.Count, sumNumerator, sumAverageEquity, enteringYears);
    }
}
