using InnoAndLogic.Scoring.Rules.Aggregation;
using InnoAndLogic.Scoring.Rules.Options;

namespace InnoAndLogic.Scoring.Rules.Evaluation;

/// <summary>The max price and upside (LLD 7.4, W-9), in the price currency.</summary>
internal static class MaxPrice {
    /// <summary>The book-value multiple the ordinary max price allows.</summary>
    internal const decimal OrdinaryBookMultiple = 3m;

    /// <summary>
    /// Min(3 × book value, k × (avg NCF + avg dividends), k × Min(avg OE, latest OE)) × r ÷ shares, with
    /// k = 100 ÷ the target return; null when an input is missing, shares ≤ 0, no r, or the result is ≤ 0.
    /// </summary>
    internal static decimal? Ordinary(CompanyFigures figures, Conversion conversion, long? sharesOutstanding, EvaluationRules rules) {
        decimal k = 100m / rules.MaxPriceTargetReturnPct;
        if (figures.BookValue is not decimal bookValue
            || figures.AverageNetCashFlow + figures.AverageDividends is not decimal cashFlowEarnings
            || OrdinaryChecks.LowerOwnerEarnings(figures.AverageOwnerEarnings, figures.LatestOwnerEarnings) is not decimal ownerEarnings)
            return null;
        decimal value = decimal.Min(OrdinaryBookMultiple * bookValue, decimal.Min(k * cashFlowEarnings, k * ownerEarnings));
        return PerShare(value, conversion, sharesOutstanding);
    }

    /// <summary>
    /// Min(book multiple × tangible common equity, k × lower earnings) × r ÷ shares (F-MP); null on the same terms as
    /// the ordinary max price.
    /// </summary>
    internal static decimal? Financial(CompanyFigures figures, Conversion conversion, long? sharesOutstanding, EvaluationRules rules) {
        decimal k = 100m / rules.MaxPriceTargetReturnPct;
        if (figures.Financial is not FinancialFigures financial
            || financial.BookMultiple is not decimal multiple
            || financial.TangibleCommonEquity is not decimal tangible
            || financial.LowerEarnings is not decimal lowerEarnings)
            return null;
        return PerShare(decimal.Min(multiple * tangible, k * lowerEarnings), conversion, sharesOutstanding);
    }

    /// <summary>A company value × r ÷ shares; null without r, without a positive share count, or when it is ≤ 0 (W-9).</summary>
    internal static decimal? PerShare(decimal value, Conversion conversion, long? sharesOutstanding) {
        if (conversion.ReportingToPriceRate is not decimal rate || sharesOutstanding is not long shares || shares <= 0)
            return null;
        decimal perShare = value * rate / shares;
        return perShare > 0m ? perShare : null;
    }

    /// <summary>(max price − price) ÷ price × 100; null when either is missing or the price is ≤ 0.</summary>
    internal static decimal? Upside(decimal? maxPrice, decimal? pricePerShare) {
        if (maxPrice is not decimal max || pricePerShare is not decimal price || price <= 0m)
            return null;
        return (max - price) / price * 100m;
    }
}
