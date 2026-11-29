using System;
using InnoAndLogic.Scoring.Rules.Aggregation;
using InnoAndLogic.Scoring.Rules.Input;

namespace InnoAndLogic.Scoring.Rules.Adapters;

/// <summary>One year's figures for W-14's economic-earnings guards, as the adapter reads them.</summary>
/// <param name="Opening">The year's opening annual sheet (<see cref="OpeningSheets.Find"/>): equity, preferred value and AOCI.</param>
/// <param name="Closing">The year's closing annual sheet: equity, preferred value and AOCI.</param>
/// <param name="OpeningShares">The share count of the opening year (tsx: income-statement average shares; EDGAR: the sheet's shares); null = not reported.</param>
/// <param name="ClosingShares">The share count of the year itself, from the same source as <paramref name="OpeningShares"/>; null = not reported.</param>
/// <param name="ReferenceShares">The count both must be near, within [0.5, 2]× (tsx: the current share count; EDGAR: the market share count); null or ≤ 0 = none, so no guard.</param>
/// <param name="NetCommonIssuance">Common stock issued less bought back in the year; positive = cash raised.</param>
/// <param name="CommonDividends">Common dividends paid in the year, ≥ 0.</param>
/// <param name="ExcludeAoci">True when the company leaves the AOCI change out of economic earnings (Q-16), as <see cref="CompanyInput.ExcludeAociFromEconomicEarnings"/>.</param>
public sealed record EconomicEarningsGuardInput(
    BalanceSheet Opening,
    BalanceSheet Closing,
    decimal? OpeningShares,
    decimal? ClosingShares,
    decimal? ReferenceShares,
    decimal NetCommonIssuance,
    decimal CommonDividends,
    bool ExcludeAoci);

/// <summary>A W-14 guard's outcome for one year, mapped onto <see cref="FinancialYear"/>'s override fields.</summary>
/// <param name="Applied">True when a guard fired, so <paramref name="Value"/> replaces the core's economic earnings (<see cref="FinancialYear.HasEconomicEarningsOverride"/>).</param>
/// <param name="Value">The guard's economic earnings (<see cref="FinancialYear.EconomicEarningsOverride"/>), before sale gains; null = no value for the year (a takeover) or no guard.</param>
public sealed record EconomicEarningsGuardResult(bool Applied, decimal? Value) {
    /// <summary>No guard fired: the core computes the year's economic earnings itself.</summary>
    public static readonly EconomicEarningsGuardResult NotApplied = new(false, null);
}

/// <summary>
/// W-14's economic-earnings guards for financial scorecards (V5), shared by both adapters from v1.2.0. Each adapter
/// supplies the figures from its own data; the thresholds and formulas are here.
/// </summary>
public static class EconomicEarningsGuards {
    /// <summary>Both share counts must be at least this multiple of the reference count.</summary>
    private const decimal MinSharesToReference = 0.5m;

    /// <summary>Both share counts must be at most this multiple of the reference count.</summary>
    private const decimal MaxSharesToReference = 2m;

    /// <summary>A raise is net issuance above this share of opening equity.</summary>
    private const decimal RaiseShareOfOpeningEquity = 0.1m;

    /// <summary>Shares growing by less than this factor count as unchanged; by more, as new shares.</summary>
    private const decimal ShareGrowthLimit = 1.05m;

    /// <summary>A takeover pays for its new shares with less than this share of their book value at the opening.</summary>
    private const decimal TakeoverPaidShareOfBook = 0.8m;

    /// <summary>
    /// The guard for one year. When both share counts are within [0.5, 2] × the reference: cash raised without new shares
    /// (issuance &gt; 10% of opening equity, shares up &lt; 5%) gives the per-share form,
    /// ((closing equity − p1) ÷ s1 − (opening equity − p0) ÷ s0) × s1 + dividends, with preferred taken out only when both
    /// sheets report it above 0, and less the AOCI change (closing − opening, when both report it) when AOCI is excluded,
    /// as the core's own rule (LLD 6.7, Q-30); many new shares without the cash for them (shares up &gt; 5%, issuance &lt; 0.8 × (s1 − s0) × opening equity ÷ s0)
    /// is a takeover, applied with no value. Otherwise, or with a figure missing, <see cref="EconomicEarningsGuardResult.NotApplied"/>.
    /// </summary>
    public static EconomicEarningsGuardResult Evaluate(EconomicEarningsGuardInput input) {
        ArgumentNullException.ThrowIfNull(input);
        if (input.Opening.Equity is not decimal openingEquity || input.Closing.Equity is not decimal closingEquity)
            return EconomicEarningsGuardResult.NotApplied;
        if (input.ReferenceShares is not decimal reference || reference <= 0m)
            return EconomicEarningsGuardResult.NotApplied;
        if (input.OpeningShares is not decimal s0 || input.ClosingShares is not decimal s1
            || !IsNearReference(s0, reference) || !IsNearReference(s1, reference))
            return EconomicEarningsGuardResult.NotApplied;

        decimal issued = input.NetCommonIssuance;
        if (issued > RaiseShareOfOpeningEquity * openingEquity && s1 < ShareGrowthLimit * s0) {
            bool bothPreferred = input.Opening.PreferredValue > 0m && input.Closing.PreferredValue > 0m;
            decimal p0 = bothPreferred ? input.Opening.PreferredValue!.Value : 0m;
            decimal p1 = bothPreferred ? input.Closing.PreferredValue!.Value : 0m;
            decimal perShare = ((closingEquity - p1) / s1 - (openingEquity - p0) / s0) * s1 + input.CommonDividends;
            return new EconomicEarningsGuardResult(true, perShare - FinancialAggregates.AociChange(input.ExcludeAoci, input.Opening, input.Closing));
        }
        if (s1 > ShareGrowthLimit * s0 && issued < TakeoverPaidShareOfBook * (s1 - s0) * openingEquity / s0)
            return new EconomicEarningsGuardResult(true, null);
        return EconomicEarningsGuardResult.NotApplied;
    }

    private static bool IsNearReference(decimal shares, decimal reference) =>
        shares >= MinSharesToReference * reference && shares <= MaxSharesToReference * reference;
}
