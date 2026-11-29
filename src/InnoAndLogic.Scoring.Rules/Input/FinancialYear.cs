using System;

namespace InnoAndLogic.Scoring.Rules.Input;

/// <summary>The extra figures of one annual year for a company in a financial group.</summary>
/// <param name="YearEnd">The period end; matches an <see cref="AnnualYear.YearEnd"/>.</param>
/// <param name="NetIncomeToCommon">Net income to common holders, reconciled by the adapter (FI-1); null = not reconciled.</param>
/// <param name="CommonDividends">Dividends paid to common holders, ≥ 0.</param>
/// <param name="SaleGains">Gains on businesses and PP&amp;E sold, ≥ 0; 0 when the adapter's guard rejects them.</param>
/// <param name="EconomicEarningsUsable">False for an accounting reset year (IFRS 17, LDTI), whose economic earnings aren't used (FI-7).</param>
/// <param name="HasEconomicEarningsOverride">W-14: an adapter guard fired, so <paramref name="EconomicEarningsOverride"/> replaces the computed figure.</param>
/// <param name="EconomicEarningsOverride">The guard's economic earnings, used only with <paramref name="HasEconomicEarningsOverride"/>; null = no value for the year.</param>
public sealed record FinancialYear(
    DateOnly YearEnd,
    decimal? NetIncomeToCommon,
    decimal CommonDividends,
    decimal SaleGains,
    bool EconomicEarningsUsable,
    bool HasEconomicEarningsOverride,
    decimal? EconomicEarningsOverride);
