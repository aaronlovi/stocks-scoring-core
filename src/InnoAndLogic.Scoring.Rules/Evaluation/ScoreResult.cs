using System.Collections.Generic;
using InnoAndLogic.Scoring.Rules.Aggregation;
using InnoAndLogic.Scoring.Rules.Common;
using InnoAndLogic.Scoring.Rules.Input;

namespace InnoAndLogic.Scoring.Rules.Evaluation;

/// <summary>Stage 2's output (LLD 7.5): one company's score on its scorecard at one price and date.</summary>
/// <param name="Scorecard">The scorecard the checks come from.</param>
/// <param name="Checks">The 16 checks, numbered 1 to 16 on that scorecard (W-11).</param>
/// <param name="Score">The number of checks passed.</param>
/// <param name="ComputableChecks">The number of checks passed or failed.</param>
/// <param name="NotAvailableChecks">The number of checks that couldn't be judged.</param>
/// <param name="MarketCap">Price × shares, in the price currency; null without both.</param>
/// <param name="DebtToEquity">Total debt ÷ equity (check 1's figure); null without equity.</param>
/// <param name="PriceToBook">Market cap ÷ converted book value (check 3's figure); null without them or a rate.</param>
/// <param name="DebtToBook">Total debt ÷ book value (check 10's figure); null on a financial scorecard.</param>
/// <param name="EstimatedReturnCashFlow">Check 6's return in percent; null on a financial scorecard or without inputs.</param>
/// <param name="EstimatedReturnOwnerEarnings">Check 7's return in percent, on the lower of average and latest OE; null on a financial scorecard or without inputs.</param>
/// <param name="MaxPrice">The highest price per share the rules accept, in the price currency; null when it can't be computed or is ≤ 0.</param>
/// <param name="PercentageUpside">(max price − price) ÷ price × 100; null without both.</param>
/// <param name="IsStale">True when the newest report is older than the stale limit (W-8).</param>
/// <param name="FxMissing">True when a needed rate is missing: price- and floor-based checks are N/A.</param>
/// <param name="ReportingToPriceUsed">The rate the figures were converted at; null for the same currency or without a rate.</param>
/// <param name="UsdToPriceUsed">The rate the USD floor was converted at; null for a USD price or without a rate.</param>
/// <param name="DisplayFigures">The figures in <paramref name="DisplayCurrency"/>: converted with a rate, else unconverted.</param>
/// <param name="DisplayCurrency">The price currency, or the effective reporting currency without a rate.</param>
public sealed record ScoreResult(
    Scorecard Scorecard,
    IReadOnlyList<CheckResult> Checks,
    int Score,
    int ComputableChecks,
    int NotAvailableChecks,
    decimal? MarketCap,
    decimal? DebtToEquity,
    decimal? PriceToBook,
    decimal? DebtToBook,
    decimal? EstimatedReturnCashFlow,
    decimal? EstimatedReturnOwnerEarnings,
    decimal? MaxPrice,
    decimal? PercentageUpside,
    bool IsStale,
    bool FxMissing,
    FxConversion? ReportingToPriceUsed,
    FxConversion? UsdToPriceUsed,
    CompanyFigures DisplayFigures,
    string DisplayCurrency);
