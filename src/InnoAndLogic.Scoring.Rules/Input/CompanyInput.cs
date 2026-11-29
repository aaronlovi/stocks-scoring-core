using System;
using System.Collections.Generic;
using InnoAndLogic.Scoring.Rules.Common;

namespace InnoAndLogic.Scoring.Rules.Input;

/// <summary>
/// One company's reported figures for stage 1 (Aggregate). Amounts are in <paramref name="ReportingCurrency"/>, in whole
/// units; a null amount is missing, 0 is a reported zero.
/// </summary>
/// <param name="CompanyKey">The adapter's id for the company, used in messages only.</param>
/// <param name="ReportingCurrency">ISO 4217 code, upper-case, of every amount in this input.</param>
/// <param name="Group">The financial group from the adapter's group map; <see cref="FinancialGroup.None"/> = the ordinary scorecard.</param>
/// <param name="ExcludeAociFromEconomicEarnings">Q-16: leave the AOCI change out of economic earnings; set by the adapter from the accounting standard and group.</param>
/// <param name="Years">Every annual year the adapter passes, newest first, with distinct year ends.</param>
/// <param name="AnnualBalanceSheets">Every annual balance sheet the adapter keeps, newest first, with distinct dates; may include one older than the oldest year.</param>
/// <param name="LatestBalanceSheet">The adapter's current balance sheet, gaps filled (EDGAR: the newest sheet; tsx: the newest complete report set).</param>
/// <param name="NewestReportDate">The latest period end of any annual or quarterly report the adapter keeps (W-5, W-8); null = none.</param>
/// <param name="FinancialYears">Empty for an ordinary company; otherwise one per annual year, newest first.</param>
/// <param name="LatestAnnualTotalAssets">Financial groups (FI-5): total assets from the newest annual sheet; null = not reported.</param>
/// <param name="LatestAnnualSeparateAccountAssets">Financial groups: separate account assets from the same sheet; null = none.</param>
/// <param name="TangibleEquityIntangibles">Financial groups (FI-6): the intangibles for tangible equity when an adapter guard fires; null = the latest sheet's intangibles.</param>
public sealed record CompanyInput(
    string CompanyKey,
    string ReportingCurrency,
    FinancialGroup Group,
    bool ExcludeAociFromEconomicEarnings,
    IReadOnlyList<AnnualYear> Years,
    IReadOnlyList<BalanceSheet> AnnualBalanceSheets,
    BalanceSheet LatestBalanceSheet,
    DateOnly? NewestReportDate,
    IReadOnlyList<FinancialYear> FinancialYears,
    decimal? LatestAnnualTotalAssets,
    decimal? LatestAnnualSeparateAccountAssets,
    decimal? TangibleEquityIntangibles);
