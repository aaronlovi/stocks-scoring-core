using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using InnoAndLogic.Scoring.Data.Fx;
using InnoAndLogic.Scoring.Rules.Common;
using Xunit;

namespace InnoAndLogic.Scoring.Data.Tests.Fx;

public class FxRateRefresherTests {
    private static readonly DateOnly Start = new(2026, 10, 26);
    private static readonly DateOnly End = new(2026, 10, 30);

    /// <summary>A fetcher that returns fixed rows per currency, or fails for the currencies listed.</summary>
    private sealed class FakeFetcher : IFxRateFetcher {
        private readonly string _source;
        private readonly HashSet<string> _failing;
        internal List<List<string>> Calls { get; } = new();

        public string Source => _source;

        internal FakeFetcher(string source, params string[] failing) {
            _source = source;
            _failing = new HashSet<string>(failing);
        }

        public Task<Result<IReadOnlyList<FxRateRow>>> Fetch(IReadOnlyList<string> currencies, DateOnly start, DateOnly end, CancellationToken ct) {
            Calls.Add(new List<string>(currencies));
            List<FxRateRow> rows = new();
            foreach (string currency in currencies) {
                if (_failing.Contains(currency))
                    return Task.FromResult(Result<IReadOnlyList<FxRateRow>>.Failure(ErrorCodes.FetchFailed, $"{_source} has no {currency}"));
                rows.Add(new FxRateRow(start, currency, "CAD", 1.5m, _source));
                rows.Add(new FxRateRow(end, currency, "CAD", 1.6m, _source));
            }
            return Task.FromResult(Result<IReadOnlyList<FxRateRow>>.Success(rows));
        }
    }

    /// <summary>A store that counts each row as new unless its pair was stored before.</summary>
    private sealed class FakeStore : IFxRateStore {
        internal List<FxRateRow> Stored { get; } = new();
        internal bool Fail { get; init; }

        public Task<Result<int>> Upsert(IReadOnlyList<FxRateRow> rows, CancellationToken ct) {
            if (Fail)
                return Task.FromResult(Result<int>.Failure(ErrorCodes.FxUnavailable, "store down"));
            Stored.AddRange(rows);
            return Task.FromResult(Result<int>.Success(rows.Count));
        }
    }

    [Fact]
    public async Task Refresh_StoresTheBankOfCanadaRowsPerCurrency() {
        FakeFetcher boc = new(FxSources.BankOfCanada);
        FakeFetcher frankfurter = new(FxSources.Frankfurter);
        FakeStore store = new();

        Result<FxRefreshReport> result = await new FxRateRefresher(boc, frankfurter, store)
            .Refresh(new List<string> { "USD", "EUR" }, Start, End, dryRun: false, CancellationToken.None);

        Assert.True(result.IsSuccess, result.ErrorMessage);
        FxRefreshReport report = result.Value!;
        Assert.False(report.DryRun);
        Assert.Equal(4, report.RowsFetched);
        Assert.Equal(4, report.RowsStored);
        Assert.Equal(new FxCurrencyRefresh("USD", FxSources.BankOfCanada, 2, 2, null), report.Currencies[0]);
        Assert.Equal(new FxCurrencyRefresh("EUR", FxSources.BankOfCanada, 2, 2, null), report.Currencies[1]);
        Assert.Empty(frankfurter.Calls);
        Assert.Equal(4, store.Stored.Count);
    }

    [Fact]
    public async Task Refresh_FallsBackToFrankfurterInOneRequestForTheFailedCurrencies() {
        FakeFetcher boc = new(FxSources.BankOfCanada, "KRW", "BRL");
        FakeFetcher frankfurter = new(FxSources.Frankfurter);
        FakeStore store = new();

        Result<FxRefreshReport> result = await new FxRateRefresher(boc, frankfurter, store)
            .Refresh(new List<string> { "USD", "KRW", "BRL" }, Start, End, dryRun: false, CancellationToken.None);

        Assert.True(result.IsSuccess);
        Assert.Equal(new List<string> { "KRW", "BRL" }, Assert.Single(frankfurter.Calls));
        Assert.Equal(FxSources.Frankfurter, result.Value!.Currencies[1].Source);
        Assert.Equal(FxSources.BankOfCanada, result.Value.Currencies[0].Source);
        Assert.Equal(6, store.Stored.Count);
    }

    [Fact]
    public async Task Refresh_WhenBothSourcesFail_ReportsFetchFailedWithTheReport() {
        FakeFetcher boc = new(FxSources.BankOfCanada, "KRW");
        FakeFetcher frankfurter = new(FxSources.Frankfurter, "KRW");
        FakeStore store = new();

        Result<FxRefreshReport> result = await new FxRateRefresher(boc, frankfurter, store)
            .Refresh(new List<string> { "USD", "KRW" }, Start, End, dryRun: false, CancellationToken.None);

        Assert.Equal(ErrorCodes.FetchFailed, result.ErrorCode);
        Assert.Contains("KRW", result.ErrorMessage);
        FxCurrencyRefresh krw = result.Value!.Currencies[1];
        Assert.Null(krw.Source);
        Assert.Equal(0, krw.RowsFetched);
        Assert.Contains("frankfurter-ecb has no KRW", krw.Failure);
        Assert.Equal(2, store.Stored.Count);   // USD is still stored
    }

    [Fact]
    public async Task Refresh_DryRun_StoresNothing() {
        FakeStore store = new();

        Result<FxRefreshReport> result = await new FxRateRefresher(new FakeFetcher(FxSources.BankOfCanada), new FakeFetcher(FxSources.Frankfurter), store)
            .Refresh(new List<string> { "USD" }, Start, End, dryRun: true, CancellationToken.None);

        Assert.True(result.Value!.DryRun);
        Assert.Equal(2, result.Value.RowsFetched);
        Assert.Equal(0, result.Value.RowsStored);
        Assert.Empty(store.Stored);
    }

    [Fact]
    public async Task Refresh_WhenTheStoreFails_ReportsIt() {
        FakeStore store = new() { Fail = true };

        Result<FxRefreshReport> result = await new FxRateRefresher(new FakeFetcher(FxSources.BankOfCanada), new FakeFetcher(FxSources.Frankfurter), store)
            .Refresh(new List<string> { "USD" }, Start, End, dryRun: false, CancellationToken.None);

        Assert.Equal(ErrorCodes.FxUnavailable, result.ErrorCode);
        Assert.Contains("store down", result.Value!.Currencies[0].Failure);
    }

    [Theory]
    [InlineData("usd")]
    [InlineData("CAD")]
    public async Task Refresh_WithAnInvalidCurrency_FailsBeforeFetching(string currency) {
        FakeFetcher boc = new(FxSources.BankOfCanada);

        Result<FxRefreshReport> result = await new FxRateRefresher(boc, new FakeFetcher(FxSources.Frankfurter), new FakeStore())
            .Refresh(new List<string> { currency }, Start, End, dryRun: false, CancellationToken.None);

        Assert.Equal(ErrorCodes.InvalidInput, result.ErrorCode);
        Assert.Empty(boc.Calls);
    }

    [Fact]
    public void DefaultCurrencies_AreTheEightOfHld62() {
        Assert.Equal(new[] { "USD", "EUR", "AUD", "GBP", "BRL", "KRW", "CNY", "HKD" }, FxRateRefresher.DefaultCurrencies);
        Assert.Equal(new DateOnly(2021, 9, 1), FxRateRefresher.BackfillStart);
    }
}
