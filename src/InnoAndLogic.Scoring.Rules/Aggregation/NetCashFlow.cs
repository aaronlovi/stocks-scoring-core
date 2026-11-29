using InnoAndLogic.Scoring.Rules.Input;

namespace InnoAndLogic.Scoring.Rules.Aggregation;

/// <summary>Net cash flow per window year (LLD 6.3).</summary>
internal static class NetCashFlow {
    /// <summary>
    /// The change in cash less net debt, common and preferred issuance; null when the year isn't valid for NCF or has
    /// no change in cash.
    /// </summary>
    internal static decimal? ForYear(AnnualYear year) {
        if (!year.ValidForNetCashFlow || year.ChangeInCash is not decimal changeInCash)
            return null;
        return changeInCash - (year.NetDebtIssuance + year.NetCommonIssuance + year.NetPreferredIssuance);
    }
}
