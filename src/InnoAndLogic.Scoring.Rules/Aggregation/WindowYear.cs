using System.Collections.Generic;
using InnoAndLogic.Scoring.Rules.Input;

namespace InnoAndLogic.Scoring.Rules.Aggregation;

/// <summary>A window year's input paired with the figures computed from it.</summary>
/// <param name="Input">The year as the adapter supplied it.</param>
/// <param name="Figures">The year's net cash flow, owner earnings and capex.</param>
internal sealed record WindowYear(AnnualYear Input, YearFigures Figures) {
    /// <summary>Each window year's figures, newest first, with capex netted and NCF's disposals judged at the window's median PP&amp;E sales.</summary>
    internal static IReadOnlyList<WindowYear> Build(IReadOnlyList<AnnualYear> window) {
        decimal medianPpeSales = OwnerEarnings.MedianPpeSales(window);
        List<WindowYear> years = new(window.Count);
        foreach (AnnualYear year in window) {
            decimal? capex = OwnerEarnings.Capex(year, medianPpeSales);
            YearFigures figures = new(
                YearEnd: year.YearEnd,
                NetCashFlow: NetCashFlow.ForYear(year, medianPpeSales),
                OwnerEarnings: OwnerEarnings.ForYear(year, capex),
                CapexPurchases: year.CapexPurchases,
                Capex: capex);
            years.Add(new WindowYear(year, figures));
        }
        return years;
    }
}
