using System;
using System.Collections.Generic;
using InnoAndLogic.Scoring.Rules.Common;
using InnoAndLogic.Scoring.Rules.Input;

namespace InnoAndLogic.Scoring.Data.Fx;

/// <summary>
/// The rates for one month-end target, each normalized to X → CAD (LLD 10.2): Bank of Canada rows as published,
/// Frankfurter's CAD → X rows inverted; per currency the Bank of Canada is preferred. Cross rates go through CAD.
/// </summary>
public sealed class FxRateSnapshot : IFxRateSnapshot {
    private readonly Dictionary<string, FxConversion> _toCadByCurrency;

    private FxRateSnapshot(DateOnly target, Dictionary<string, FxConversion> toCadByCurrency) {
        Target = target;
        _toCadByCurrency = toCadByCurrency;
    }

    /// <inheritdoc />
    public DateOnly Target { get; }

    /// <summary>
    /// The snapshot from <paramref name="rows"/>: a row counts only when <see cref="MonthEnd.IsWithinLag"/> accepts its
    /// date (the same test Evaluate applies), it is against CAD, and its source is known; per currency and source the
    /// newest row wins, then the Bank of Canada over Frankfurter.
    /// </summary>
    public static FxRateSnapshot Create(DateOnly target, int maxLagDays, IReadOnlyList<FxRateRow> rows) {
        ArgumentNullException.ThrowIfNull(rows);
        Dictionary<string, FxConversion> bankOfCanada = new(StringComparer.Ordinal);
        Dictionary<string, FxConversion> frankfurter = new(StringComparer.Ordinal);

        foreach (FxRateRow row in rows) {
            if (!MonthEnd.IsWithinLag(row.RateDate, target, maxLagDays) || row.Rate <= 0m)
                continue;
            if (row.Source == FxSources.BankOfCanada && row.QuoteCurrency == FxSources.PivotCurrency)
                KeepNewest(bankOfCanada, row.BaseCurrency, new FxConversion(row.Rate, row.RateDate, row.Source));
            else if (row.Source == FxSources.Frankfurter && row.BaseCurrency == FxSources.PivotCurrency)
                KeepNewest(frankfurter, row.QuoteCurrency, new FxConversion(1m / row.Rate, row.RateDate, row.Source));
        }

        foreach ((string currency, FxConversion fallback) in frankfurter)
            bankOfCanada.TryAdd(currency, fallback);
        return new FxRateSnapshot(target, bankOfCanada);
    }

    /// <inheritdoc />
    public FxConversion? Get(string from, string to) {
        if (!CurrencyCode.IsValid(from))
            throw new ArgumentException($"'{from}' is not a currency code.", nameof(from));
        if (!CurrencyCode.IsValid(to))
            throw new ArgumentException($"'{to}' is not a currency code.", nameof(to));
        if (from == to)
            return new FxConversion(1m, Target, "same-currency");

        FxConversion? fromLeg = ToCad(from);
        FxConversion? toLeg = ToCad(to);
        if (fromLeg is null || toLeg is null)
            return null;
        if (to == FxSources.PivotCurrency)
            return fromLeg;
        if (from == FxSources.PivotCurrency)
            return new FxConversion(1m / toLeg.Rate, toLeg.RateDate, toLeg.Source);

        DateOnly olderDate = fromLeg.RateDate < toLeg.RateDate ? fromLeg.RateDate : toLeg.RateDate;
        string source = fromLeg.Source == toLeg.Source ? fromLeg.Source : fromLeg.Source + "+" + toLeg.Source;
        return new FxConversion(fromLeg.Rate / toLeg.Rate, olderDate, source);
    }

    /// <summary>CAD per one unit of <paramref name="currency"/>; CAD itself is 1, dated on the target.</summary>
    private FxConversion? ToCad(string currency) {
        if (currency == FxSources.PivotCurrency)
            return new FxConversion(1m, Target, FxSources.PivotCurrency);
        return _toCadByCurrency.TryGetValue(currency, out FxConversion? rate) ? rate : null;
    }

    private static void KeepNewest(Dictionary<string, FxConversion> rates, string currency, FxConversion candidate) {
        if (!rates.TryGetValue(currency, out FxConversion? current) || candidate.RateDate > current.RateDate)
            rates[currency] = candidate;
    }
}
