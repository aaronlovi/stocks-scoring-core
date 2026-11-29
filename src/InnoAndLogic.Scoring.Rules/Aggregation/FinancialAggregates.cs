using System;
using System.Collections.Generic;
using InnoAndLogic.Scoring.Rules.Common;
using InnoAndLogic.Scoring.Rules.Input;
using InnoAndLogic.Scoring.Rules.Math;
using InnoAndLogic.Scoring.Rules.Options;

namespace InnoAndLogic.Scoring.Rules.Aggregation;

/// <summary>The financial scorecard's figures (V5, LLD 6.7).</summary>
internal static class FinancialAggregates {
    /// <summary>F-16 looks at the newest years only, at most this many.</summary>
    internal const int ConsistencyMaxYears = 5;

    /// <summary>F-16's per-year hurdle for banks and lenders, as a fraction of average common equity.</summary>
    internal const decimal BankConsistencyHurdle = 0.10m;

    /// <summary>F-13: a year's growth factor is never below this.</summary>
    internal const decimal GrowthFactorFloor = 0.01m;

    /// <summary>
    /// The financial figures from the financial years whose year end is a window year. <paramref name="latest"/> decides
    /// whether the newest year's net income counts as banks' and lenders' latest net income.
    /// </summary>
    internal static FinancialFigures Compute(
        CompanyInput input, IReadOnlyList<AnnualYear> window, LatestYearFigures latest, AggregationRules rules) {
        Dictionary<DateOnly, AnnualYear> windowYearsByEnd = new();
        foreach (AnnualYear year in window)
            windowYearsByEnd[year.YearEnd] = year;

        List<FinancialYearFigures> years = new();
        decimal commonDividendsSum = 0m;
        foreach (FinancialYear financialYear in input.FinancialYears) {
            if (!windowYearsByEnd.TryGetValue(financialYear.YearEnd, out AnnualYear? annualYear))
                continue;
            years.Add(YearFigures(financialYear, annualYear, input.AnnualBalanceSheets, input.ExcludeAociFromEconomicEarnings, rules));
            commonDividendsSum += financialYear.CommonDividends;
        }

        int minYears = rules.MinFinancialYears;
        decimal? averageNetIncome = AverageOf(years, minYears, year => year.NetIncome);
        decimal? averageEconomicEarnings = AverageOf(years, minYears, year => year.EconomicEarnings);
        decimal? averageCommonDividends = years.Count >= minYears ? DecimalMath.MeanOrNull(commonDividendsSum, years.Count) : null;

        decimal? latestNetIncome = LatestNetIncome(input.Group, years, latest);
        decimal? lowerEarnings = LowerEarnings(averageNetIncome, averageEconomicEarnings, latestNetIncome);

        RoeResult roeNetIncome = ReturnOnEquity.Compute(Candidates(years, year => year.NetIncome), minYears);
        RoeResult roeEconomic = ReturnOnEquity.Compute(Candidates(years, year => year.EconomicEarnings), minYears);

        QualityFigures quality = Quality(years, minYears);
        GrowthFigures growth = Growth(years, minYears);
        ConsistencyFigures consistency = Consistency(years, input.Group);
        EquityToAssetsFigures equityToAssets = EquityToAssets(input);

        return new FinancialFigures {
            AverageNetIncome = averageNetIncome,
            AverageEconomicEarnings = averageEconomicEarnings,
            AverageCommonDividends = averageCommonDividends,
            LatestNetIncome = latestNetIncome,
            LowerEarnings = lowerEarnings,
            RoeNetIncome = roeNetIncome,
            RoeEconomic = roeEconomic,
            BookMultiple = BookMultiple(roeNetIncome, roeEconomic),
            Payout = lowerEarnings > 0m ? averageCommonDividends / lowerEarnings : null,
            Quality = quality.Quality,
            QualityYears = quality.Years,
            QualityDenominatorNonPositive = quality.DenominatorNonPositive,
            Growth = growth.Growth,
            GrowthYears = growth.Years,
            ConsistencyYears = consistency.Years,
            ConsistencyPassingYears = consistency.PassingYears,
            EquityToAssetsPct = equityToAssets.Pct,
            NetAssetsNonPositive = equityToAssets.NetAssetsNonPositive,
            TangibleCommonEquity = TangibleCommonEquity(input),
            Years = years,
        };
    }

    /// <summary>One year's net income, economic earnings and average common equity (FI-1, FI-2, FI-4, W-14, Q-16).</summary>
    internal static FinancialYearFigures YearFigures(
        FinancialYear financialYear, AnnualYear annualYear, IReadOnlyList<BalanceSheet> annualSheets, bool excludeAoci, AggregationRules rules) {
        BalanceSheet? closing = AnnualSheets.Closing(financialYear.YearEnd, annualSheets);
        BalanceSheet? opening = AnnualSheets.Opening(financialYear.YearEnd, annualSheets, rules);
        decimal? closingEquity = closing?.Equity;
        decimal? openingEquity = opening?.Equity;   // an opening sheet without equity counts as no opening

        decimal? averageCommonEquity = null;
        if (closingEquity is decimal closingValue) {
            if (openingEquity is decimal openingValue) {
                decimal preferred = opening!.PreferredValue is decimal openingPreferred && closing!.PreferredValue is decimal closingPreferred
                    ? decimal.Min(openingPreferred, closingPreferred)
                    : 0m;
                averageCommonEquity = (openingValue - preferred + (closingValue - preferred)) / 2m;
            } else {
                averageCommonEquity = closingValue - (closing!.PreferredValue ?? 0m);
            }
        }

        decimal? economicEarnings;
        if (!financialYear.EconomicEarningsUsable)
            economicEarnings = null;
        else if (financialYear.HasEconomicEarningsOverride)
            economicEarnings = financialYear.EconomicEarningsOverride;
        else if (openingEquity is decimal startEquity && closingEquity is decimal endEquity)
            economicEarnings = endEquity - startEquity - AociChange(excludeAoci, opening!, closing!)
                + financialYear.CommonDividends - annualYear.NetCommonIssuance - annualYear.NetPreferredIssuance;
        else
            economicEarnings = null;

        return new FinancialYearFigures(
            YearEnd: financialYear.YearEnd,
            NetIncome: financialYear.NetIncomeToCommon - financialYear.SaleGains,
            EconomicEarnings: economicEarnings - financialYear.SaleGains,
            AverageCommonEquity: averageCommonEquity);
    }

    /// <summary>The AOCI change to leave out of economic earnings; 0 when not excluded or missing on either sheet.</summary>
    internal static decimal AociChange(bool excludeAoci, BalanceSheet opening, BalanceSheet closing) =>
        excludeAoci && opening.Aoci is decimal openingAoci && closing.Aoci is decimal closingAoci ? closingAoci - openingAoci : 0m;

    private static decimal? AverageOf(IReadOnlyList<FinancialYearFigures> years, int minYears, Func<FinancialYearFigures, decimal?> figure) {
        decimal sum = 0m;
        int count = 0;
        foreach (FinancialYearFigures year in years) {
            if (figure(year) is decimal value) {
                sum += value;
                count++;
            }
        }
        return count >= minYears ? DecimalMath.MeanOrNull(sum, count) : null;
    }

    private static decimal? LatestNetIncome(FinancialGroup group, IReadOnlyList<FinancialYearFigures> years, LatestYearFigures latest) {
        if (group != FinancialGroup.Bank && group != FinancialGroup.Lender)
            return null;
        if (!latest.NewestYearCounts || years.Count == 0 || years[0].YearEnd != latest.NewestYearEnd)
            return null;
        return years[0].NetIncome;
    }

    private static decimal? LowerEarnings(decimal? averageNetIncome, decimal? averageEconomicEarnings, decimal? latestNetIncome) {
        if (averageNetIncome is not decimal netIncome || averageEconomicEarnings is not decimal economicEarnings)
            return null;
        decimal lower = decimal.Min(netIncome, economicEarnings);
        return latestNetIncome is decimal latest ? decimal.Min(lower, latest) : lower;
    }

    private static List<RoeCandidate> Candidates(IReadOnlyList<FinancialYearFigures> years, Func<FinancialYearFigures, decimal?> numerator) {
        List<RoeCandidate> candidates = new(years.Count);
        foreach (FinancialYearFigures year in years)
            candidates.Add(new RoeCandidate(year.YearEnd, numerator(year), year.AverageCommonEquity));
        return candidates;
    }

    /// <summary>(Min ROE − 3) ÷ (10 − 3), clamped to 0..3; null without both values or with a sign fail.</summary>
    private static decimal? BookMultiple(RoeResult roeNetIncome, RoeResult roeEconomic) {
        if (roeNetIncome.Value is not decimal netIncomeRoe || roeEconomic.Value is not decimal economicRoe)
            return null;
        if (roeNetIncome.SignFail || roeEconomic.SignFail)
            return null;
        decimal multiple = (decimal.Min(netIncomeRoe, economicRoe) - 3m) / (10m - 3m);
        return decimal.Clamp(multiple, 0m, 3m);
    }

    /// <summary>F-10's ratio and its year count.</summary>
    /// <param name="Quality">Σ economic earnings ÷ Σ net income; null below the minimum or with a non-positive denominator.</param>
    /// <param name="Years">The number of years with all three figures and positive equity.</param>
    /// <param name="DenominatorNonPositive">True when those years' net income sums to ≤ 0.</param>
    private sealed record QualityFigures(decimal? Quality, int Years, bool DenominatorNonPositive);

    private static QualityFigures Quality(IReadOnlyList<FinancialYearFigures> years, int minYears) {
        decimal economicSum = 0m;
        decimal netIncomeSum = 0m;
        int count = 0;
        foreach (FinancialYearFigures year in years) {
            if (year.NetIncome is decimal netIncome && year.EconomicEarnings is decimal economic && year.AverageCommonEquity > 0m) {
                netIncomeSum += netIncome;
                economicSum += economic;
                count++;
            }
        }
        if (count < minYears)
            return new QualityFigures(null, count, false);
        if (netIncomeSum <= 0m)
            return new QualityFigures(null, count, true);
        return new QualityFigures(economicSum / netIncomeSum, count, false);
    }

    /// <summary>F-13's growth rate and its year count.</summary>
    /// <param name="Growth">The geometric mean of the yearly factors less 1; null below the minimum years.</param>
    /// <param name="Years">The number of years with economic earnings and positive equity.</param>
    private sealed record GrowthFigures(decimal? Growth, int Years);

    /// <summary>
    /// Each year's factor is Max(0.01, 1 + EE ÷ Max(0.25 × avgEq, avgEq − EE ÷ 2)); the growth is the nth root of their
    /// product less 1, computed as the product of each factor's nth root so a long window can't overflow.
    /// </summary>
    private static GrowthFigures Growth(IReadOnlyList<FinancialYearFigures> years, int minYears) {
        List<decimal> factors = new(years.Count);
        foreach (FinancialYearFigures year in years) {
            if (year.EconomicEarnings is decimal economic && year.AverageCommonEquity is decimal equity && equity > 0m) {
                decimal denominator = decimal.Max(0.25m * equity, equity - economic / 2m);
                factors.Add(decimal.Max(GrowthFactorFloor, 1m + economic / denominator));
            }
        }
        if (factors.Count < minYears)
            return new GrowthFigures(null, factors.Count);

        decimal geometricMean = 1m;
        foreach (decimal factor in factors)
            geometricMean *= DecimalMath.NthRoot(factor, factors.Count);
        return new GrowthFigures(geometricMean - 1m, factors.Count);
    }

    /// <summary>F-16's year counts.</summary>
    /// <param name="Years">The number of the newest years (at most 5) with economic earnings and average common equity.</param>
    /// <param name="PassingYears">How many of them clear the group's hurdle.</param>
    private sealed record ConsistencyFigures(int Years, int PassingYears);

    private static ConsistencyFigures Consistency(IReadOnlyList<FinancialYearFigures> years, FinancialGroup group) {
        bool tenPercentHurdle = group == FinancialGroup.Bank || group == FinancialGroup.Lender;
        int counted = 0;
        int passing = 0;
        foreach (FinancialYearFigures year in years) {
            if (counted == ConsistencyMaxYears)
                break;
            if (year.EconomicEarnings is not decimal economic || year.AverageCommonEquity is not decimal equity)
                continue;
            counted++;
            bool passes = equity > 0m && (tenPercentHurdle ? economic / equity >= BankConsistencyHurdle : economic > 0m);
            if (passes)
                passing++;
        }
        return new ConsistencyFigures(counted, passing);
    }

    /// <summary>F-1's ratio and flag.</summary>
    /// <param name="Pct">100 × equity ÷ net assets; null when a figure is missing or net assets are ≤ 0.</param>
    /// <param name="NetAssetsNonPositive">True when total assets less separate account assets are ≤ 0.</param>
    private sealed record EquityToAssetsFigures(decimal? Pct, bool NetAssetsNonPositive);

    private static EquityToAssetsFigures EquityToAssets(CompanyInput input) {
        if (input.LatestAnnualTotalAssets is not decimal totalAssets)
            return new EquityToAssetsFigures(null, false);
        decimal netAssets = totalAssets - (input.LatestAnnualSeparateAccountAssets ?? 0m);
        if (netAssets <= 0m)
            return new EquityToAssetsFigures(null, true);
        decimal? equity = input.AnnualBalanceSheets.Count > 0 ? input.AnnualBalanceSheets[0].Equity : null;
        return new EquityToAssetsFigures(100m * equity / netAssets, false);
    }

    private static decimal? TangibleCommonEquity(CompanyInput input) {
        BalanceSheet latestSheet = input.LatestBalanceSheet;
        decimal newestAnnualPreferred = input.AnnualBalanceSheets.Count > 0 ? input.AnnualBalanceSheets[0].PreferredValue ?? 0m : 0m;
        return latestSheet.Equity - newestAnnualPreferred - latestSheet.Goodwill - (input.TangibleEquityIntangibles ?? latestSheet.Intangibles);
    }
}
