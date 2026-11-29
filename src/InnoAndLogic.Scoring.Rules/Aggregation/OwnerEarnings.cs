using System.Collections.Generic;
using InnoAndLogic.Scoring.Rules.Input;
using InnoAndLogic.Scoring.Rules.Math;

namespace InnoAndLogic.Scoring.Rules.Aggregation;

/// <summary>Capex netting (W-4) and owner earnings per window year (LLD 6.2).</summary>
internal static class OwnerEarnings {
    /// <summary>The median of the window years' PP&amp;E sales, zero-sale and net-of-sales years included; 0 for no years.</summary>
    internal static decimal MedianPpeSales(IReadOnlyList<AnnualYear> windowYears) {
        if (windowYears.Count == 0)
            return 0m;
        List<decimal> sales = new(windowYears.Count);
        foreach (AnnualYear year in windowYears)
            sales.Add(year.PpeSales);
        return DecimalMath.Median(sales);
    }

    /// <summary>
    /// The year's capex net of PP&amp;E sales capped at the median, never below 0; a net-of-sales figure isn't netted again.
    /// Null when the year has no capex figure.
    /// </summary>
    internal static decimal? Capex(AnnualYear year, decimal medianPpeSales) {
        if (year.CapexPurchases is not decimal purchases)
            return null;
        if (year.CapexIsNetOfSales)
            return decimal.Max(0m, purchases);
        return decimal.Max(0m, purchases - decimal.Min(year.PpeSales, medianPpeSales));
    }

    /// <summary>
    /// The year's owner earnings: reported operating cash flow less capex (V1), else the rebuild from net income.
    /// Null when the year isn't valid for owner earnings, when capex is unknown and the year has depreciation or
    /// depletion, or when it has neither operating cash flow nor net income. Unknown capex without them counts as 0.
    /// </summary>
    internal static decimal? ForYear(AnnualYear year, decimal? capex) {
        if (!year.ValidForOwnerEarnings)
            return null;

        decimal depreciationAndDepletion = year.DepreciationAndAmortization + year.Depletion;
        decimal knownCapex;
        if (capex is decimal netCapex)
            knownCapex = netCapex;
        else if (depreciationAndDepletion > 0m)
            return null;
        else
            knownCapex = 0m;

        if (year.ReportedOperatingCashFlow is decimal operatingCashFlow)
            return operatingCashFlow - knownCapex;
        if (year.NetIncome is not decimal netIncome)
            return null;
        return netIncome + depreciationAndDepletion + year.DeferredTax + year.OtherNonCash + year.WorkingCapitalChange - knownCapex;
    }
}
