using InnoAndLogic.Scoring.Rules.Input;

namespace InnoAndLogic.Scoring.Rules.Aggregation;

/// <summary>Net cash flow per window year (LLD 6.3).</summary>
internal static class NetCashFlow {
    /// <summary>
    /// The change in cash less net debt, common and preferred issuance, and less disposal proceeds (Q-32): business-sale
    /// proceeds in full, and PP&amp;E sales above <paramref name="medianPpeSales"/>, the window's median (W-4). Null when the
    /// year isn't valid for NCF or has no change in cash.
    /// </summary>
    internal static decimal? ForYear(AnnualYear year, decimal medianPpeSales) {
        if (!year.ValidForNetCashFlow || year.ChangeInCash is not decimal changeInCash)
            return null;
        decimal issuance = year.NetDebtIssuance + year.NetCommonIssuance + year.NetPreferredIssuance;
        decimal disposals = year.BusinessSaleProceeds + decimal.Max(0m, year.PpeSales - medianPpeSales);
        return changeInCash - issuance - disposals;
    }
}
