using System;

namespace InnoAndLogic.Scoring.Data.Fx;

/// <summary>One stored or fetched rate, as published: one unit of the base currency costs <paramref name="Rate"/> units of the quote currency.</summary>
/// <param name="RateDate">The day the source published the rate for.</param>
/// <param name="BaseCurrency">ISO 4217 code of the currency priced.</param>
/// <param name="QuoteCurrency">ISO 4217 code of the currency the rate is in.</param>
/// <param name="Rate">Quote-currency units per one base-currency unit, &gt; 0.</param>
/// <param name="Source">The source's id, <see cref="FxSources.BankOfCanada"/> or <see cref="FxSources.Frankfurter"/>.</param>
public sealed record FxRateRow(DateOnly RateDate, string BaseCurrency, string QuoteCurrency, decimal Rate, string Source);
