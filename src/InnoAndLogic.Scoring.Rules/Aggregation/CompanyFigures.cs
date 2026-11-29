using System;

namespace InnoAndLogic.Scoring.Rules.Aggregation;

/// <summary>One window year's figures, for display and the moat score.</summary>
/// <param name="YearEnd">The fiscal year's period end.</param>
/// <param name="NetCashFlow">The year's net cash flow; null = the year doesn't count for NCF.</param>
/// <param name="OwnerEarnings">The year's owner earnings; null = the year doesn't count for OE.</param>
/// <param name="CapexPurchases">Gross capex as supplied; null = no capex figure (the moat's capex ratio uses this).</param>
/// <param name="Capex">Capex net of PP&amp;E sales per W-4, never below 0; null = unknown.</param>
public sealed record YearFigures(
    DateOnly YearEnd,
    decimal? NetCashFlow,
    decimal? OwnerEarnings,
    decimal? CapexPurchases,
    decimal? Capex);
