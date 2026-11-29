using System;
using System.Collections.Generic;
using System.Globalization;
using InnoAndLogic.Scoring.Rules.Aggregation;
using InnoAndLogic.Scoring.Rules.Common;
using InnoAndLogic.Scoring.Rules.Options;

namespace InnoAndLogic.Scoring.Rules.Evaluation;

/// <summary>The financial scorecards' checks F-1..F-16 (V5, LLD 7.3). Thresholds are constants, as for the ordinary checks.</summary>
internal static class FinancialChecks {
    internal const decimal BankMinEquityToAssetsPct = 5m;
    internal const decimal LenderMinEquityToAssetsPct = 10m;
    internal const decimal InsurerMinEquityToAssetsPct = 5m;
    internal const decimal InvestmentMinEquityToAssetsPct = 30m;
    internal const decimal MinEarningsYieldPct = 5m;
    internal const decimal MaxEarningsYieldPct = 40m;
    internal const decimal MaxPayout = 0.70m;
    internal const decimal MinQuality = 0.80m;
    internal const decimal MinGrowth = 0.07m;
    internal const int MinConsistencyYears = 3;

    /// <summary>
    /// F-1..F-16 on unconverted <paramref name="figures"/> for its group. Missing financial figures (only possible for
    /// hand-made or damaged figures) count as all null.
    /// </summary>
    internal static IReadOnlyList<CheckResult> Evaluate(CompanyFigures figures, Conversion conversion, decimal? marketCap, EvaluationRules rules) {
        FinancialFigures financial = figures.Financial ?? new FinancialFigures();
        decimal? r = conversion.ReportingToPriceRate;
        decimal? netIncomeYield = Checks.ReturnPct(financial.AverageNetIncome, r, marketCap);

        return new List<CheckResult> {
            Capital(financial, figures.Group),
            Size(figures, financial, conversion, rules),
            Price(financial, r, marketCap),
            Checks.Positive(4, "Earnings positive", financial.AverageNetIncome),
            Checks.Positive(5, "Economic earnings positive", financial.AverageEconomicEarnings),
            Checks.Above(6, "Return big enough", netIncomeYield, MinEarningsYieldPct),
            Checks.AtLeast(7, "Return on lower earnings", Checks.ReturnPct(financial.LowerEarnings, r, marketCap), rules.FinancialLowerEarningsYieldPct),
            Checks.Below(8, "Return not too big", netIncomeYield, MaxEarningsYieldPct),
            Payout(financial),
            Quality(financial),
            Checks.Positive(11, "Retained earnings positive", figures.AdjustedRetainedEarnings),
            OrdinaryChecks.History(figures.HistoryYears),
            Checks.AtLeast(13, "Growth", financial.Growth, MinGrowth),
            Checks.Roe(14, "ROE on NI", financial.RoeNetIncome),
            Checks.Roe(15, "ROE on economic earnings", financial.RoeEconomic),
            Consistency(financial),
        };
    }

    /// <summary>F-1's minimum equity ÷ net assets, in percent, for the group.</summary>
    internal static decimal MinEquityToAssetsPct(FinancialGroup group) => group switch {
        FinancialGroup.Bank => BankMinEquityToAssetsPct,
        FinancialGroup.Lender => LenderMinEquityToAssetsPct,
        FinancialGroup.Insurer => InsurerMinEquityToAssetsPct,
        FinancialGroup.Investment => InvestmentMinEquityToAssetsPct,
        _ => throw new ArgumentOutOfRangeException(nameof(group), group, "Not a financial group."),
    };

    private static CheckResult Capital(FinancialFigures financial, FinancialGroup group) {
        decimal minimum = MinEquityToAssetsPct(group);
        string threshold = Checks.Threshold("≥ ", minimum);
        if (financial.NetAssetsNonPositive)
            return new CheckResult(1, "Capital", null, threshold, CheckOutcome.Fail);
        return new CheckResult(1, "Capital", financial.EquityToAssetsPct, threshold,
            Checks.Outcome(financial.EquityToAssetsPct, value => value >= minimum));
    }

    /// <summary>F-2: tangible common equity (book value without it) × r above the floor; N/A without both rates.</summary>
    private static CheckResult Size(CompanyFigures figures, FinancialFigures financial, Conversion conversion, EvaluationRules rules) {
        const int Number = 2;
        const string Name = "Size";
        if (conversion.BookValueFloor is not decimal floor || conversion.ReportingToPriceRate is not decimal rate)
            return new CheckResult(Number, Name, null, Checks.Threshold("> ", rules.BookValueFloorUsd) + " USD", CheckOutcome.NotAvailable);
        string threshold = Checks.Threshold("> ", floor) + " " + conversion.PriceCurrency;
        decimal? equity = (financial.TangibleCommonEquity ?? figures.BookValue) * rate;
        return new CheckResult(Number, Name, equity, threshold, Checks.Outcome(equity, value => value > floor));
    }

    /// <summary>
    /// F-3: market cap ÷ (TCE × r) at most the book multiple. N/A without the market cap or r; Fail on either ROE's
    /// sign fail (Q-21); then N/A without a multiple or TCE; Fail when TCE ≤ 0.
    /// </summary>
    private static CheckResult Price(FinancialFigures financial, decimal? r, decimal? marketCap) {
        const int Number = 3;
        const string Name = "Price";
        string threshold = financial.BookMultiple is decimal shownMultiple ? Checks.Threshold("≤ ", shownMultiple) : "≤ the book multiple";
        if (marketCap is not decimal cap || r is not decimal rate)
            return new CheckResult(Number, Name, null, threshold, CheckOutcome.NotAvailable);
        if (financial.RoeNetIncome.SignFail || financial.RoeEconomic.SignFail)
            return new CheckResult(Number, Name, null, threshold, CheckOutcome.Fail);
        if (financial.BookMultiple is not decimal multiple || financial.TangibleCommonEquity is not decimal tangible)
            return new CheckResult(Number, Name, null, threshold, CheckOutcome.NotAvailable);
        decimal? priceToTangible = Checks.Ratio(cap, tangible * rate);
        if (tangible <= 0m)
            return new CheckResult(Number, Name, priceToTangible, threshold, CheckOutcome.Fail);
        return new CheckResult(Number, Name, priceToTangible, threshold, cap <= multiple * tangible * rate ? CheckOutcome.Pass : CheckOutcome.Fail);
    }

    private static CheckResult Payout(FinancialFigures financial) {
        string threshold = Checks.Threshold("≤ ", MaxPayout);
        if (financial.LowerEarnings is not decimal lower)
            return new CheckResult(9, "Payout", null, threshold, CheckOutcome.NotAvailable);
        if (lower <= 0m)
            return new CheckResult(9, "Payout", null, threshold, CheckOutcome.Fail);
        return new CheckResult(9, "Payout", financial.Payout, threshold, Checks.Outcome(financial.Payout, value => value <= MaxPayout));
    }

    private static CheckResult Quality(FinancialFigures financial) {
        string threshold = Checks.Threshold("≥ ", MinQuality);
        if (financial.QualityDenominatorNonPositive)
            return new CheckResult(10, "Quality", null, threshold, CheckOutcome.Fail);
        return new CheckResult(10, "Quality", financial.Quality, threshold, Checks.Outcome(financial.Quality, value => value >= MinQuality));
    }

    /// <summary>F-16: at least Max(1, n − 1) of the n consistency years pass; N/A below three years.</summary>
    private static CheckResult Consistency(FinancialFigures financial) {
        const int Number = 16;
        const string Name = "Consistency";
        int years = financial.ConsistencyYears;
        if (years < MinConsistencyYears) {
            string notAvailable = string.Create(CultureInfo.InvariantCulture, $"≥ {MinConsistencyYears} years");
            return new CheckResult(Number, Name, null, notAvailable, CheckOutcome.NotAvailable);
        }
        int requiredYears = int.Max(1, years - 1);
        string threshold = string.Create(CultureInfo.InvariantCulture, $"≥ {requiredYears} of {years} years");
        return new CheckResult(Number, Name, financial.ConsistencyPassingYears, threshold,
            financial.ConsistencyPassingYears >= requiredYears ? CheckOutcome.Pass : CheckOutcome.Fail);
    }
}
