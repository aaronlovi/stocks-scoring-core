using System;
using System.Collections.Generic;

namespace InnoAndLogic.Scoring.Rules.Aggregation;

/// <summary>
/// The financial scorecard's stage-1 figures (LLD 6.7), for a company in a financial group. Each aggregate needs
/// <see cref="Options.AggregationRules.MinFinancialYears"/> years with the figure, else it is null (W-10).
/// </summary>
public sealed record FinancialFigures {
    /// <summary>The mean net income to common less sale gains; null below the minimum years.</summary>
    public decimal? AverageNetIncome { get; init; }

    /// <summary>The mean economic earnings; null below the minimum years.</summary>
    public decimal? AverageEconomicEarnings { get; init; }

    /// <summary>The mean common dividends; null below the minimum years.</summary>
    public decimal? AverageCommonDividends { get; init; }

    /// <summary>Banks and lenders (Q-24): the newest passed year's net income, when it counts; null otherwise.</summary>
    public decimal? LatestNetIncome { get; init; }

    /// <summary>The lower of the two averages (and, for banks and lenders, the latest net income); null when either average is null (O-12).</summary>
    public decimal? LowerEarnings { get; init; }

    /// <summary>ROE on net income over matched years (F-14), with the financial minimum years.</summary>
    public RoeResult RoeNetIncome { get; init; } = RoeResult.Empty;

    /// <summary>ROE on economic earnings over matched years (F-15), with the financial minimum years.</summary>
    public RoeResult RoeEconomic { get; init; } = RoeResult.Empty;

    /// <summary>The price-to-tangible-equity multiple F-3 allows, 0 to 3; null without both ROEs or with a sign fail (O-7).</summary>
    public decimal? BookMultiple { get; init; }

    /// <summary>Average common dividends ÷ lower earnings (F-9); null when lower earnings are null or ≤ 0.</summary>
    public decimal? Payout { get; init; }

    /// <summary>Σ economic earnings ÷ Σ net income over the quality years (F-10); null below the minimum or with a sum of net income ≤ 0.</summary>
    public decimal? Quality { get; init; }

    /// <summary>The number of years with net income, economic earnings and positive average common equity.</summary>
    public int QualityYears { get; init; }

    /// <summary>True when the quality years' net income sums to ≤ 0: F-10 fails.</summary>
    public bool QualityDenominatorNonPositive { get; init; }

    /// <summary>The yearly growth rate of the economic-earnings index (F-13), e.g. 0.07 = 7%; null below the minimum years.</summary>
    public decimal? Growth { get; init; }

    /// <summary>The number of years with economic earnings and positive average common equity.</summary>
    public int GrowthYears { get; init; }

    /// <summary>The number of the newest years (at most 5) with economic earnings and average common equity (F-16's n).</summary>
    public int ConsistencyYears { get; init; }

    /// <summary>How many of those years pass: return ≥ 10% for banks and lenders, &gt; 0 for insurers and investment companies.</summary>
    public int ConsistencyPassingYears { get; init; }

    /// <summary>100 × the newest annual sheet's equity ÷ (total assets − separate account assets) (F-1); null when a figure is missing or net assets are ≤ 0.</summary>
    public decimal? EquityToAssetsPct { get; init; }

    /// <summary>True when total assets less separate account assets are ≤ 0: F-1 fails (O-6).</summary>
    public bool NetAssetsNonPositive { get; init; }

    /// <summary>Latest equity − the newest annual sheet's preferred − goodwill − intangibles (the guard's, when given) (FI-6); null without equity.</summary>
    public decimal? TangibleCommonEquity { get; init; }

    /// <summary>Each financial window year's figures, newest first, for display.</summary>
    public IReadOnlyList<FinancialYearFigures> Years { get; init; } = Array.Empty<FinancialYearFigures>();
}

/// <summary>One financial window year's figures.</summary>
/// <param name="YearEnd">The fiscal year's period end.</param>
/// <param name="NetIncome">Net income to common less sale gains; null without net income to common.</param>
/// <param name="EconomicEarnings">Economic earnings less sale gains (FI-2, W-14); null in a reset year, without an opening, or with a null override.</param>
/// <param name="AverageCommonEquity">The mean of opening and closing equity less preferred, or the closing alone without an opening (FI-4); null without closing equity.</param>
public sealed record FinancialYearFigures(DateOnly YearEnd, decimal? NetIncome, decimal? EconomicEarnings, decimal? AverageCommonEquity);
