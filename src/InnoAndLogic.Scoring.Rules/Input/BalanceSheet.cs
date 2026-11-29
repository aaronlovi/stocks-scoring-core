using System;

namespace InnoAndLogic.Scoring.Rules.Input;

/// <summary>One balance sheet, annual or the adapter's current one.</summary>
/// <param name="ReportDate">The balance sheet's period end.</param>
/// <param name="Equity">Total stockholders' equity; null = not reported.</param>
/// <param name="Goodwill">Goodwill; 0 when missing.</param>
/// <param name="Intangibles">Intangible assets excluding goodwill; 0 when missing.</param>
/// <param name="LongTermDebt">Long-term debt, including finance and capital leases where the source includes them; 0 when missing.</param>
/// <param name="CurrentDebt">Debt due within a year; 0 when missing.</param>
/// <param name="RetainedEarnings">Retained earnings, or the adapter's estimate; null = neither.</param>
/// <param name="RetainedEarningsEstimated">True when <paramref name="RetainedEarnings"/> is the adapter's estimate (from the nearest sheet with the figure).</param>
/// <param name="PreferredValue">Financial groups: the carrying value of preferred shares; null = none reported.</param>
/// <param name="Aoci">Accumulated other comprehensive income, for financial groups under Q-16; null = not reported.</param>
public sealed record BalanceSheet(
    DateOnly ReportDate,
    decimal? Equity,
    decimal Goodwill,
    decimal Intangibles,
    decimal LongTermDebt,
    decimal CurrentDebt,
    decimal? RetainedEarnings,
    bool RetainedEarningsEstimated,
    decimal? PreferredValue,
    decimal? Aoci);
