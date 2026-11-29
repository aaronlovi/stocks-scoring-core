using System;
using System.Collections.Generic;
using InnoAndLogic.Scoring.Rules.Common;
using InnoAndLogic.Scoring.Rules.Input;

namespace InnoAndLogic.Scoring.Rules.Tests.Support;

/// <summary>Valid synthetic inputs for unit tests; change one field with a <c>with</c> expression.</summary>
internal static class TestInputs {
    internal static DateOnly Date(string isoDate) => DateOnly.Parse(isoDate);

    internal static AnnualYear Year(string yearEnd) => new(
        YearEnd: Date(yearEnd),
        ValidForNetCashFlow: true,
        ValidForOwnerEarnings: true,
        NetIncome: 100m,
        ReportedOperatingCashFlow: 150m,
        DepreciationAndAmortization: 40m,
        Depletion: 0m,
        DeferredTax: 5m,
        OtherNonCash: 2m,
        WorkingCapitalChange: 3m,
        CapexPurchases: 50m,
        CapexIsNetOfSales: false,
        PpeSales: 1m,
        ChangeInCash: 10m,
        NetDebtIssuance: 0m,
        NetCommonIssuance: 0m,
        NetPreferredIssuance: 0m,
        DividendsPaid: 20m);

    internal static BalanceSheet Sheet(string reportDate) => new(
        ReportDate: Date(reportDate),
        Equity: 1_000m,
        Goodwill: 0m,
        Intangibles: 0m,
        LongTermDebt: 200m,
        CurrentDebt: 50m,
        RetainedEarnings: 400m,
        RetainedEarningsEstimated: false,
        PreferredValue: null,
        Aoci: null);

    internal static FinancialYear FinancialYearFor(string yearEnd) => new(
        YearEnd: Date(yearEnd),
        NetIncomeToCommon: 90m,
        CommonDividends: 20m,
        SaleGains: 0m,
        EconomicEarningsUsable: true,
        HasEconomicEarningsOverride: false,
        EconomicEarningsOverride: null);

    /// <summary>An ordinary company with years and annual sheets at the given year ends, newest first.</summary>
    internal static CompanyInput Company(params string[] yearEndsNewestFirst) {
        List<AnnualYear> years = new();
        List<BalanceSheet> sheets = new();
        foreach (string yearEnd in yearEndsNewestFirst) {
            years.Add(Year(yearEnd));
            sheets.Add(Sheet(yearEnd));
        }
        BalanceSheet latest = sheets.Count > 0 ? sheets[0] : Sheet("2025-12-31");
        return new CompanyInput(
            CompanyKey: "TEST",
            ReportingCurrency: "USD",
            Group: FinancialGroup.None,
            ExcludeAociFromEconomicEarnings: false,
            Years: years,
            AnnualBalanceSheets: sheets,
            LatestBalanceSheet: latest,
            NewestReportDate: latest.ReportDate,
            FinancialYears: Array.Empty<FinancialYear>(),
            LatestAnnualTotalAssets: null,
            LatestAnnualSeparateAccountAssets: null,
            TangibleEquityIntangibles: null);
    }

    /// <summary>A bank with one financial year per annual year.</summary>
    internal static CompanyInput Bank(params string[] yearEndsNewestFirst) {
        List<FinancialYear> financialYears = new();
        foreach (string yearEnd in yearEndsNewestFirst)
            financialYears.Add(FinancialYearFor(yearEnd));
        return Company(yearEndsNewestFirst) with {
            Group = FinancialGroup.Bank,
            FinancialYears = financialYears,
            LatestAnnualTotalAssets = 10_000m,
        };
    }

    /// <summary>A US-dollar quote on 2026-11-28 (month-end target 2026-10-31), with no FX rates.</summary>
    internal static MarketInput Market(decimal? price = 10m, long? shares = 1_000_000) => new(
        PricePerShare: price,
        PriceDate: Date("2026-11-27"),
        PriceCurrency: "USD",
        SharesOutstanding: shares,
        ReportingToPrice: null,
        UsdToPrice: null,
        ReportingCurrencyOverride: null,
        ScoringDate: Date("2026-11-28"));

    internal static FxConversion Rate(decimal rate, string rateDate, string source = "boc") => new(rate, Date(rateDate), source);
}
