using System;

namespace InnoAndLogic.Scoring.Rules.Input;

/// <summary>One annual income and cash-flow statement, with signs normalized by the adapter.</summary>
/// <param name="YearEnd">The fiscal year's period end.</param>
/// <param name="ValidForNetCashFlow">The statement counts for net cash flow (tsx: V9; EDGAR: always true).</param>
/// <param name="ValidForOwnerEarnings">The statement counts for owner earnings (tsx: V8 source faults; EDGAR: always true).</param>
/// <param name="NetIncome">Net income to all holders, as in the cash-flow reconciliation; null = not reported.</param>
/// <param name="ReportedOperatingCashFlow">Total operating cash flow, else continuing operations (V1, V1b); null = not reported.</param>
/// <param name="DepreciationAndAmortization">Total D&amp;A counted once, normally ≥ 0; a combined figure with depletion goes here, with <paramref name="Depletion"/> 0.</param>
/// <param name="Depletion">Depletion, ≥ 0; 0 when it is inside <paramref name="DepreciationAndAmortization"/>.</param>
/// <param name="DeferredTax">Deferred tax as reported in the reconciliation (add-back sign).</param>
/// <param name="OtherNonCash">Other non-cash items (add-back sign).</param>
/// <param name="WorkingCapitalChange">Change in working capital, cash-flow sign: positive = cash released.</param>
/// <param name="CapexPurchases">Capital spending, positive = spent; null = no capex figure at all (W-4).</param>
/// <param name="CapexIsNetOfSales">True when <paramref name="CapexPurchases"/> is already net of PP&amp;E sales: it isn't netted again, but the sales still enter the median.</param>
/// <param name="PpeSales">Proceeds from PP&amp;E sales, ≥ 0; 0 when none.</param>
/// <param name="ChangeInCash">The year's change in cash; null = not reported (0 supplied by the adapter for a year valid for NCF without one).</param>
/// <param name="NetDebtIssuance">Net debt issued, positive = cash raised.</param>
/// <param name="NetCommonIssuance">Net common shares issued (proceeds − buybacks), positive = cash raised.</param>
/// <param name="NetPreferredIssuance">Net preferred shares issued, positive = cash raised.</param>
/// <param name="DividendsPaid">Dividends paid, ≥ 0; 0 when missing (R-3).</param>
public sealed record AnnualYear(
    DateOnly YearEnd,
    bool ValidForNetCashFlow,
    bool ValidForOwnerEarnings,
    decimal? NetIncome,
    decimal? ReportedOperatingCashFlow,
    decimal DepreciationAndAmortization,
    decimal Depletion,
    decimal DeferredTax,
    decimal OtherNonCash,
    decimal WorkingCapitalChange,
    decimal? CapexPurchases,
    bool CapexIsNetOfSales,
    decimal PpeSales,
    decimal? ChangeInCash,
    decimal NetDebtIssuance,
    decimal NetCommonIssuance,
    decimal NetPreferredIssuance,
    decimal DividendsPaid) {
    /// <summary>
    /// Cash received in the year for businesses or subsidiaries sold, ≥ 0; 0 when none or not reported (v1.3.0, Q-32). Not
    /// investments or PP&amp;E. Adapters pass the reported proceeds (net of cash disposed where the source reports it so) and
    /// never a negative: a negative source figure counts as no proceeds. Net cash flow leaves it out.
    /// </summary>
    public decimal BusinessSaleProceeds { get; init; }
}
