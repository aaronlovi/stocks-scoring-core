using System;
using System.Collections.Generic;
using InnoAndLogic.Scoring.Rules.Aggregation;
using InnoAndLogic.Scoring.Rules.Common;
using InnoAndLogic.Scoring.Rules.Input;
using InnoAndLogic.Scoring.Rules.Options;

namespace InnoAndLogic.Scoring.Rules.Evaluation;

/// <summary>The rates stage 2 converts with (W-7, LLD 7.1); never an implicit 1 across currencies.</summary>
/// <param name="ReportingToPriceRate">r: price-currency units per reporting-currency unit; 1 for the same currency; null = no usable rate.</param>
/// <param name="UsdToPriceRate">u: price-currency units per US dollar; 1 for a US-dollar price; null = no usable rate.</param>
/// <param name="ReportingToPriceUsed">The rate behind r; null when r is 1 or missing.</param>
/// <param name="UsdToPriceUsed">The rate behind u; null when u is 1 or missing.</param>
/// <param name="ReportingCurrency">The effective reporting currency: the override, else the figures'.</param>
/// <param name="PriceCurrency">The price's currency.</param>
/// <param name="BookValueFloor">Check 2's floor in the price currency (the USD floor × u); null without u.</param>
public sealed record Conversion(
    decimal? ReportingToPriceRate,
    decimal? UsdToPriceRate,
    FxConversion? ReportingToPriceUsed,
    FxConversion? UsdToPriceUsed,
    string ReportingCurrency,
    string PriceCurrency,
    decimal? BookValueFloor) {
    /// <summary>True when either rate is missing: the price- or floor-based checks are N/A and the result is flagged.</summary>
    public bool FxMissing => ReportingToPriceRate is null || UsdToPriceRate is null;

    internal static Conversion Resolve(CompanyFigures figures, MarketInput market, EvaluationRules rules) {
        DateOnly target = MonthEnd.Target(market.ScoringDate);
        string reportingCurrency = market.ReportingCurrencyOverride ?? figures.ReportingCurrency;

        FxConversion? reportingToPriceUsed = reportingCurrency == market.PriceCurrency ? null : Usable(market.ReportingToPrice, target, rules);
        decimal? reportingToPrice = reportingCurrency == market.PriceCurrency ? 1m : reportingToPriceUsed?.Rate;

        FxConversion? usdToPriceUsed = market.PriceCurrency == UsDollar ? null : Usable(market.UsdToPrice, target, rules);
        decimal? usdToPrice = market.PriceCurrency == UsDollar ? 1m : usdToPriceUsed?.Rate;

        return new Conversion(
            ReportingToPriceRate: reportingToPrice,
            UsdToPriceRate: usdToPrice,
            ReportingToPriceUsed: reportingToPriceUsed,
            UsdToPriceUsed: usdToPriceUsed,
            ReportingCurrency: reportingCurrency,
            PriceCurrency: market.PriceCurrency,
            BookValueFloor: rules.BookValueFloorUsd * usdToPrice);
    }

    /// <summary>Price × shares when both are positive; null otherwise (LLD 7.1).</summary>
    internal static decimal? MarketCap(MarketInput market) {
        if (market.PricePerShare is not decimal price || price <= 0m)
            return null;
        if (market.SharesOutstanding is not long shares || shares <= 0)
            return null;
        return price * shares;
    }

    /// <summary>
    /// The figures with every amount multiplied by <paramref name="rate"/>, labelled <paramref name="currency"/>; ratios,
    /// percentages, counts and dates unchanged. A rate of 1 returns the same figures.
    /// </summary>
    internal static CompanyFigures Scale(CompanyFigures figures, decimal rate, string currency) {
        if (rate == 1m && currency == figures.ReportingCurrency)
            return figures;

        List<YearFigures> years = new(figures.Years.Count);
        foreach (YearFigures year in figures.Years) {
            years.Add(year with {
                NetCashFlow = year.NetCashFlow * rate,
                OwnerEarnings = year.OwnerEarnings * rate,
                CapexPurchases = year.CapexPurchases * rate,
                Capex = year.Capex * rate,
            });
        }

        return figures with {
            ReportingCurrency = currency,
            Equity = figures.Equity * rate,
            Goodwill = figures.Goodwill * rate,
            Intangibles = figures.Intangibles * rate,
            BookValue = figures.BookValue * rate,
            LongTermDebt = figures.LongTermDebt * rate,
            CurrentDebt = figures.CurrentDebt * rate,
            TotalDebt = figures.TotalDebt * rate,
            LatestDividendsPaid = figures.LatestDividendsPaid * rate,
            AverageNetCashFlow = figures.AverageNetCashFlow * rate,
            AverageDividends = figures.AverageDividends * rate,
            AverageOwnerEarnings = figures.AverageOwnerEarnings * rate,
            LatestOwnerEarnings = figures.LatestOwnerEarnings * rate,
            LatestNetCashFlow = figures.LatestNetCashFlow * rate,
            RoeCashFlow = Scale(figures.RoeCashFlow, rate),
            RoeOwnerEarnings = Scale(figures.RoeOwnerEarnings, rate),
            AdjustedRetainedEarnings = figures.AdjustedRetainedEarnings * rate,
            OldestRetainedEarnings = figures.OldestRetainedEarnings * rate,
            Financial = figures.Financial is null ? null : Scale(figures.Financial, rate),
            Years = years,
        };
    }

    private const string UsDollar = "USD";

    private static FxConversion? Usable(FxConversion? rate, DateOnly target, EvaluationRules rules) =>
        rate is not null && MonthEnd.IsWithinLag(rate.RateDate, target, rules.MaxFxRateLagDays) ? rate : null;

    private static RoeResult Scale(RoeResult roe, decimal rate) {
        List<RoeYear> years = new(roe.Years.Count);
        foreach (RoeYear year in roe.Years)
            years.Add(year with { Numerator = year.Numerator * rate, AverageEquity = year.AverageEquity * rate });
        return roe with { SumNumerator = roe.SumNumerator * rate, SumAverageEquity = roe.SumAverageEquity * rate, Years = years };
    }

    private static FinancialFigures Scale(FinancialFigures financial, decimal rate) {
        List<FinancialYearFigures> years = new(financial.Years.Count);
        foreach (FinancialYearFigures year in financial.Years) {
            years.Add(year with {
                NetIncome = year.NetIncome * rate,
                EconomicEarnings = year.EconomicEarnings * rate,
                AverageCommonEquity = year.AverageCommonEquity * rate,
            });
        }
        return financial with {
            AverageNetIncome = financial.AverageNetIncome * rate,
            AverageEconomicEarnings = financial.AverageEconomicEarnings * rate,
            AverageCommonDividends = financial.AverageCommonDividends * rate,
            LatestNetIncome = financial.LatestNetIncome * rate,
            LowerEarnings = financial.LowerEarnings * rate,
            RoeNetIncome = Scale(financial.RoeNetIncome, rate),
            RoeEconomic = Scale(financial.RoeEconomic, rate),
            TangibleCommonEquity = financial.TangibleCommonEquity * rate,
            Years = years,
        };
    }
}
