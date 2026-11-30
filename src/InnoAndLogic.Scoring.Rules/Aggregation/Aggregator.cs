using System;
using System.Collections.Generic;
using InnoAndLogic.Scoring.Rules.Common;
using InnoAndLogic.Scoring.Rules.Input;
using InnoAndLogic.Scoring.Rules.Options;

namespace InnoAndLogic.Scoring.Rules.Aggregation;

/// <summary>Stage 1: one company's reported figures to its <see cref="CompanyFigures"/> (LLD 6).</summary>
public static class Aggregator {
    /// <summary>
    /// Validates the input and the rules, then computes the window, per-year figures, averages, latest year, ROE,
    /// retained earnings and balance-sheet figures. Fails with <see cref="ErrorCodes.InvalidInput"/> or
    /// <see cref="ErrorCodes.InvalidOptions"/>; missing figures give null figures, never a failure.
    /// </summary>
    public static Result<CompanyFigures> Aggregate(CompanyInput input, AggregationRules rules) {
        ArgumentNullException.ThrowIfNull(input);
        ArgumentNullException.ThrowIfNull(rules);

        Result inputResult = InputValidator.Validate(input);
        if (inputResult.IsFailure)
            return Result<CompanyFigures>.Failure(inputResult.ErrorCode, inputResult.ErrorMessage);
        Result rulesResult = rules.Validate();
        if (rulesResult.IsFailure)
            return Result<CompanyFigures>.Failure(rulesResult.ErrorCode, rulesResult.ErrorMessage);

        IReadOnlyList<AnnualYear> window = Window.Select(input.Years, rules.WindowYears);
        IReadOnlyList<WindowYear> windowYears = WindowYear.Build(window);
        WindowAverages averages = WindowAverages.Compute(windowYears);
        LatestYearFigures latest = LatestYear.Compute(input.Years, windowYears, input.NewestReportDate, rules.LatestYearMaxAgeDays);
        RoeResults roe = ReturnOnEquity.ForWindow(windowYears, input.AnnualBalanceSheets, rules);
        RetainedEarningsFigures retainedEarnings = RetainedEarnings.Compute(window, input.Years, input.AnnualBalanceSheets, input.LatestBalanceSheet);
        BalanceSheet latestSheet = input.LatestBalanceSheet;

        List<YearFigures> years = new(windowYears.Count);
        foreach (WindowYear year in windowYears)
            years.Add(year.Figures);

        CompanyFigures figures = new() {
            ReportingCurrency = input.ReportingCurrency,
            Group = input.Group,
            NewestReportDate = input.NewestReportDate,
            HistoryYears = window.Count,
            NewestYearEnd = latest.NewestYearEnd,
            LatestBalanceSheetDate = latestSheet.ReportDate,
            Equity = latestSheet.Equity,
            Goodwill = latestSheet.Goodwill,
            Intangibles = latestSheet.Intangibles,
            BookValue = latestSheet.Equity - AnnualSheets.NewestAnnualPreferred(input.AnnualBalanceSheets) - (latestSheet.Goodwill + latestSheet.Intangibles),
            LongTermDebt = latestSheet.LongTermDebt,
            CurrentDebt = latestSheet.CurrentDebt,
            TotalDebt = latestSheet.LongTermDebt + latestSheet.CurrentDebt,
            LatestDividendsPaid = latest.LatestDividendsPaid,
            AverageNetCashFlow = averages.AverageNetCashFlow,
            AverageDividends = averages.AverageDividends,
            AverageOwnerEarnings = averages.AverageOwnerEarnings,
            LatestOwnerEarnings = latest.LatestOwnerEarnings,
            LatestNetCashFlow = latest.LatestNetCashFlow,
            NetCashFlowYears = averages.NetCashFlowYears,
            OwnerEarningsYears = averages.OwnerEarningsYears,
            RoeCashFlow = roe.CashFlow,
            RoeOwnerEarnings = roe.OwnerEarnings,
            AdjustedRetainedEarnings = retainedEarnings.Adjusted,
            OldestRetainedEarnings = retainedEarnings.Oldest,
            CurrentRetainedEarningsEstimated = retainedEarnings.CurrentEstimated,
            OldestRetainedEarningsEstimated = retainedEarnings.OldestEstimated,
            Financial = input.Group == FinancialGroup.None ? null : FinancialAggregates.Compute(input, window, latest, rules),
            Years = years,
        };
        return Result<CompanyFigures>.Success(figures);
    }
}
