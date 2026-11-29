using System.Collections.Generic;
using InnoAndLogic.Scoring.Rules.Math;

namespace InnoAndLogic.Scoring.Rules.Aggregation;

/// <summary>The window averages of W-6 (LLD 6.3); each mean is sum ÷ count, unrounded.</summary>
/// <param name="AverageNetCashFlow">The mean of the years with a net cash flow; null = none.</param>
/// <param name="AverageDividends">The mean dividends over the same years as <paramref name="AverageNetCashFlow"/>; null = none.</param>
/// <param name="AverageOwnerEarnings">The mean of the years with owner earnings; null = none.</param>
/// <param name="NetCashFlowYears">The number of years with a net cash flow.</param>
/// <param name="OwnerEarningsYears">The number of years with owner earnings.</param>
internal sealed record WindowAverages(
    decimal? AverageNetCashFlow,
    decimal? AverageDividends,
    decimal? AverageOwnerEarnings,
    int NetCashFlowYears,
    int OwnerEarningsYears) {
    internal static WindowAverages Compute(IReadOnlyList<WindowYear> years) {
        decimal netCashFlowSum = 0m;
        decimal dividendsSum = 0m;
        decimal ownerEarningsSum = 0m;
        int netCashFlowYears = 0;
        int ownerEarningsYears = 0;

        foreach (WindowYear year in years) {
            if (year.Figures.NetCashFlow is decimal netCashFlow) {
                netCashFlowSum += netCashFlow;
                dividendsSum += year.Input.DividendsPaid;
                netCashFlowYears++;
            }
            if (year.Figures.OwnerEarnings is decimal ownerEarnings) {
                ownerEarningsSum += ownerEarnings;
                ownerEarningsYears++;
            }
        }

        return new WindowAverages(
            AverageNetCashFlow: DecimalMath.MeanOrNull(netCashFlowSum, netCashFlowYears),
            AverageDividends: DecimalMath.MeanOrNull(dividendsSum, netCashFlowYears),
            AverageOwnerEarnings: DecimalMath.MeanOrNull(ownerEarningsSum, ownerEarningsYears),
            NetCashFlowYears: netCashFlowYears,
            OwnerEarningsYears: ownerEarningsYears);
    }
}
