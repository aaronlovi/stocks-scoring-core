using System;
using System.Collections.Generic;
using InnoAndLogic.Scoring.Rules.Common;

namespace InnoAndLogic.Scoring.Rules.Aggregation;

/// <summary>
/// Stage 1's output (LLD 6.8): every figure stage 2 reads, in the reporting currency. Consumers store it as JSON through
/// <see cref="CompanyFiguresJson"/>; <see cref="Version"/> gates stage 2.
/// </summary>
public sealed record CompanyFigures {
    /// <summary>The figures version this package writes and reads.</summary>
    public const int CurrentVersion = 1;

    /// <summary>The version the figures were written with; stage 2 rejects an unknown one.</summary>
    public int Version { get; init; } = CurrentVersion;

    /// <summary>ISO 4217 code of every amount below.</summary>
    public string ReportingCurrency { get; init; } = "";

    /// <summary>The company's financial group; <see cref="FinancialGroup.None"/> = the ordinary scorecard.</summary>
    public FinancialGroup Group { get; init; }

    /// <summary>The latest period end of any report the adapter keeps (W-8's stale flag); null = none.</summary>
    public DateOnly? NewestReportDate { get; init; }

    /// <summary>The number of window years (W-2, check 12).</summary>
    public int HistoryYears { get; init; }

    /// <summary>The newest passed year's end, valid or not; null = no years.</summary>
    public DateOnly? NewestYearEnd { get; init; }

    /// <summary>The date of the latest balance sheet.</summary>
    public DateOnly LatestBalanceSheetDate { get; init; }

    /// <summary>Total stockholders' equity on the latest sheet; null = not reported.</summary>
    public decimal? Equity { get; init; }

    /// <summary>Goodwill on the latest sheet.</summary>
    public decimal Goodwill { get; init; }

    /// <summary>Intangibles excluding goodwill on the latest sheet.</summary>
    public decimal Intangibles { get; init; }

    /// <summary>Common equity less goodwill and intangibles: equity − the newest annual sheet's preferred value (Q-33, v1.3.0) − (goodwill + intangibles); null without equity.</summary>
    public decimal? BookValue { get; init; }

    /// <summary>Long-term debt on the latest sheet.</summary>
    public decimal LongTermDebt { get; init; }

    /// <summary>Debt due within a year on the latest sheet.</summary>
    public decimal CurrentDebt { get; init; }

    /// <summary>Long-term plus current debt.</summary>
    public decimal TotalDebt { get; init; }

    /// <summary>The newest passed year's dividends, for display; null = no years.</summary>
    public decimal? LatestDividendsPaid { get; init; }

    /// <summary>The mean net cash flow over the window years with one; null = none.</summary>
    public decimal? AverageNetCashFlow { get; init; }

    /// <summary>The mean dividends over the same years as the average net cash flow; null = none.</summary>
    public decimal? AverageDividends { get; init; }

    /// <summary>The mean owner earnings over the window years with them; null = none.</summary>
    public decimal? AverageOwnerEarnings { get; init; }

    /// <summary>The newest passed year's owner earnings (W-5); null when it has none or the newest report is too old.</summary>
    public decimal? LatestOwnerEarnings { get; init; }

    /// <summary>The newest passed year's net cash flow (W-5), for display; null on the same terms.</summary>
    public decimal? LatestNetCashFlow { get; init; }

    /// <summary>The number of window years with a net cash flow.</summary>
    public int NetCashFlowYears { get; init; }

    /// <summary>The number of window years with owner earnings.</summary>
    public int OwnerEarningsYears { get; init; }

    /// <summary>ROE on net cash flow plus dividends (check 14).</summary>
    public RoeResult RoeCashFlow { get; init; } = RoeResult.Empty;

    /// <summary>ROE on owner earnings (checks 15 and 16).</summary>
    public RoeResult RoeOwnerEarnings { get; init; } = RoeResult.Empty;

    /// <summary>Current retained earnings plus the add-backs after the oldest window year (check 11); null without current retained earnings.</summary>
    public decimal? AdjustedRetainedEarnings { get; init; }

    /// <summary>Retained earnings at the oldest window year's end (check 13), from its annual sheet or, without one, estimated back from the nearest later sheet (LLD 6.6); null without that figure.</summary>
    public decimal? OldestRetainedEarnings { get; init; }

    /// <summary>True when the latest sheet's retained earnings are the adapter's estimate.</summary>
    public bool CurrentRetainedEarningsEstimated { get; init; }

    /// <summary>True when <see cref="OldestRetainedEarnings"/> is an estimate: the adapter's, or the core's back-estimate.</summary>
    public bool OldestRetainedEarningsEstimated { get; init; }

    /// <summary>The financial scorecard's figures; null for an ordinary company.</summary>
    public FinancialFigures? Financial { get; init; }

    /// <summary>Each window year's figures, newest first, for display and the moat score.</summary>
    public IReadOnlyList<YearFigures> Years { get; init; } = Array.Empty<YearFigures>();
}

/// <summary>One window year's figures, for display and the moat score.</summary>
/// <param name="YearEnd">The fiscal year's period end.</param>
/// <param name="NetCashFlow">The year's net cash flow; null = the year doesn't count for NCF.</param>
/// <param name="OwnerEarnings">The year's owner earnings; null = the year doesn't count for OE.</param>
/// <param name="CapexPurchases">Gross capex as supplied; null = no capex figure (the moat's capex ratio uses this).</param>
/// <param name="Capex">Capex net of PP&amp;E sales per W-4, never below 0; null = unknown.</param>
public sealed record YearFigures(
    DateOnly YearEnd,
    decimal? NetCashFlow,
    decimal? OwnerEarnings,
    decimal? CapexPurchases,
    decimal? Capex);
