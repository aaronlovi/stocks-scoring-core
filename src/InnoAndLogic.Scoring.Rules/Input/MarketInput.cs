using System;

namespace InnoAndLogic.Scoring.Rules.Input;

/// <summary>The market figures for stage 2 (Evaluate): the price, the share count and the FX rates.</summary>
/// <param name="PricePerShare">The share price in <paramref name="PriceCurrency"/>; null or ≤ 0 = no quote.</param>
/// <param name="PriceDate">The date of the price; null = unknown.</param>
/// <param name="PriceCurrency">ISO 4217 code of the price.</param>
/// <param name="SharesOutstanding">The share count; null or ≤ 0 = unknown.</param>
/// <param name="ReportingToPrice">The rate from the effective reporting currency (the override, else the figures') to the price currency; null when they're equal, or no rate.</param>
/// <param name="UsdToPrice">The rate from US dollars to the price currency; null when the price is in US dollars, or no rate.</param>
/// <param name="ReportingCurrencyOverride">tsx's reporting-currency override, applied in stage 2; null = the figures' reporting currency.</param>
/// <param name="ScoringDate">Today for live scores, the as-of date for snapshots.</param>
public sealed record MarketInput(
    decimal? PricePerShare,
    DateOnly? PriceDate,
    string PriceCurrency,
    long? SharesOutstanding,
    FxConversion? ReportingToPrice,
    FxConversion? UsdToPrice,
    string? ReportingCurrencyOverride,
    DateOnly ScoringDate);
