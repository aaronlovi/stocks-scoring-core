using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using InnoAndLogic.Scoring.Rules.Common;

namespace InnoAndLogic.Scoring.Data.Fx;

/// <summary>One currency's part of a refresh.</summary>
/// <param name="Currency">The currency refreshed against CAD.</param>
/// <param name="Source">The source whose rows were kept; null when both failed.</param>
/// <param name="RowsFetched">The rows the source returned for the range.</param>
/// <param name="RowsStored">The rows inserted; 0 on a dry run, and fewer than fetched for rates already stored.</param>
/// <param name="Failure">Why the currency got no rows, or why they weren't stored; null on success.</param>
public sealed record FxCurrencyRefresh(string Currency, string? Source, int RowsFetched, int RowsStored, string? Failure);

/// <summary>A refresh's outcome per currency, for the caller's log and alert.</summary>
/// <param name="Currencies">One entry per currency, in the order asked.</param>
/// <param name="RowsFetched">The rows fetched in all.</param>
/// <param name="RowsStored">The rows inserted in all.</param>
/// <param name="DryRun">True when nothing was stored.</param>
public sealed record FxRefreshReport(IReadOnlyList<FxCurrencyRefresh> Currencies, int RowsFetched, int RowsStored, bool DryRun);

/// <summary>
/// Fetches and stores rates (LLD 10.3), for EDGAR's command and tsx's hosted service and tsx-ops command. Per currency
/// the primary source (the Bank of Canada) is tried; the currencies it fails for go to the fallback (Frankfurter) in one
/// request. When a currency gets no rows from either, the result is <see cref="ErrorCodes.FetchFailed"/>, and when a
/// store fails, <see cref="ErrorCodes.FxUnavailable"/>; either way the result still carries the report, and the rows
/// that were fetched are stored.
/// </summary>
public sealed class FxRateRefresher {
    /// <summary>The currencies both consumers need against CAD (HLD 6.2).</summary>
    public static readonly IReadOnlyList<string> DefaultCurrencies = new[] { "USD", "EUR", "AUD", "GBP", "BRL", "KRW", "CNY", "HKD" };

    /// <summary>The first day of the backfill (LLD 10.3).</summary>
    public static readonly DateOnly BackfillStart = new(2021, 9, 1);

    private readonly IFxRateFetcher _primary;
    private readonly IFxRateFetcher _fallback;
    private readonly IFxRateStore _store;

    /// <param name="primary">Tried first for each currency: the Bank of Canada.</param>
    /// <param name="fallback">Asked once for the currencies the primary failed for: Frankfurter.</param>
    /// <param name="store">Where the fetched rows go, unless it's a dry run.</param>
    public FxRateRefresher(IFxRateFetcher primary, IFxRateFetcher fallback, IFxRateStore store) {
        ArgumentNullException.ThrowIfNull(primary);
        ArgumentNullException.ThrowIfNull(fallback);
        ArgumentNullException.ThrowIfNull(store);
        _primary = primary;
        _fallback = fallback;
        _store = store;
    }

    /// <summary>Fetches <paramref name="currencies"/> (each ≠ CAD) from <paramref name="start"/> to <paramref name="end"/> and stores the rows unless <paramref name="dryRun"/>.</summary>
    public async Task<Result<FxRefreshReport>> Refresh(IReadOnlyList<string> currencies, DateOnly start, DateOnly end, bool dryRun, CancellationToken ct) {
        Result valid = FxFetching.ValidateRequest(currencies, start, end);
        if (valid.IsFailure)
            return Result<FxRefreshReport>.Failure(valid.ErrorCode, valid.ErrorMessage);

        List<CurrencyFetch> fetches = new(currencies.Count);
        List<string> needFallback = new();
        foreach (string currency in currencies) {
            Result<IReadOnlyList<FxRateRow>> fetched = await _primary.Fetch(new[] { currency }, start, end, ct);
            if (fetched.IsSuccess) {
                fetches.Add(new CurrencyFetch(currency, _primary.Source, fetched.Value!, null));
            } else {
                fetches.Add(new CurrencyFetch(currency, null, Array.Empty<FxRateRow>(), $"{_primary.Source}: {fetched.ErrorMessage}"));
                needFallback.Add(currency);
            }
        }
        if (needFallback.Count > 0)
            await ApplyFallback(fetches, needFallback, start, end, ct);

        return await Store(fetches, dryRun, ct);
    }

    /// <summary>One request to the fallback for every currency the primary failed for; its rows replace the failure.</summary>
    private async Task ApplyFallback(List<CurrencyFetch> fetches, List<string> currencies, DateOnly start, DateOnly end, CancellationToken ct) {
        Result<IReadOnlyList<FxRateRow>> fetched = await _fallback.Fetch(currencies, start, end, ct);
        for (int i = 0; i < fetches.Count; i++) {
            CurrencyFetch fetch = fetches[i];
            if (fetch.Source is not null)
                continue;
            if (fetched.IsFailure) {
                fetches[i] = fetch with { Failure = $"{fetch.Failure}; {_fallback.Source}: {fetched.ErrorMessage}" };
                continue;
            }
            List<FxRateRow> rows = new();
            foreach (FxRateRow row in fetched.Value!) {
                if (NonPivotCurrency(row) == fetch.Currency)
                    rows.Add(row);
            }
            fetches[i] = new CurrencyFetch(fetch.Currency, _fallback.Source, rows, null);
        }
    }

    private async Task<Result<FxRefreshReport>> Store(List<CurrencyFetch> fetches, bool dryRun, CancellationToken ct) {
        List<FxCurrencyRefresh> report = new(fetches.Count);
        List<string> fetchFailures = new();
        List<string> storeFailures = new();
        int fetchedTotal = 0;
        int storedTotal = 0;

        foreach (CurrencyFetch fetch in fetches) {
            if (fetch.Source is null) {
                fetchFailures.Add($"{fetch.Currency} ({fetch.Failure})");
                report.Add(new FxCurrencyRefresh(fetch.Currency, null, 0, 0, fetch.Failure));
                continue;
            }
            fetchedTotal += fetch.Rows.Count;
            int stored = 0;
            string? failure = null;
            if (!dryRun && fetch.Rows.Count > 0) {
                Result<int> upsert = await _store.Upsert(fetch.Rows, ct);
                if (upsert.IsSuccess) {
                    stored = upsert.Value;
                } else {
                    failure = upsert.ErrorMessage;
                    storeFailures.Add($"{fetch.Currency} ({failure})");
                }
            }
            storedTotal += stored;
            report.Add(new FxCurrencyRefresh(fetch.Currency, fetch.Source, fetch.Rows.Count, stored, failure));
        }

        FxRefreshReport refresh = new(report, fetchedTotal, storedTotal, dryRun);
        if (fetchFailures.Count > 0)
            return new Result<FxRefreshReport>(ErrorCodes.FetchFailed, "no rates for " + string.Join(", ", fetchFailures), refresh);
        if (storeFailures.Count > 0)
            return new Result<FxRefreshReport>(ErrorCodes.FxUnavailable, "not stored for " + string.Join(", ", storeFailures), refresh);
        return Result<FxRefreshReport>.Success(refresh);
    }

    private static string NonPivotCurrency(FxRateRow row) =>
        row.BaseCurrency == FxSources.PivotCurrency ? row.QuoteCurrency : row.BaseCurrency;

    /// <summary>One currency's fetch before storing.</summary>
    /// <param name="Currency">The currency.</param>
    /// <param name="Source">The source that answered; null while every source has failed.</param>
    /// <param name="Rows">Its rows; empty on failure.</param>
    /// <param name="Failure">The sources' errors so far; null on success.</param>
    private sealed record CurrencyFetch(string Currency, string? Source, IReadOnlyList<FxRateRow> Rows, string? Failure);
}
