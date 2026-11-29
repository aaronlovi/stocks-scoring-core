using System;
using System.Collections.Generic;
using System.Net;
using System.Net.Http;
using System.Threading;
using System.Threading.Tasks;
using InnoAndLogic.Scoring.Data.Fx;
using InnoAndLogic.Scoring.Data.Tests.Support;
using InnoAndLogic.Scoring.Rules.Common;
using Xunit;

namespace InnoAndLogic.Scoring.Data.Tests.Fx;

public class BankOfCanadaFetcherTests {
    // The Valet observations format (captured 2026-11-29), with synthetic values.
    private const string UsdSample = """
        {
            "terms": { "url": "https://www.bankofcanada.ca/terms/" },
            "seriesDetail": { "FXUSDCAD": { "label": "USD/CAD", "description": "synthetic", "dimension": { "key": "d", "name": "Date" } } },
            "observations": [
                { "d": "2026-10-29", "FXUSDCAD": { "v": "1.2345" } },
                { "d": "2026-10-30", "FXUSDCAD": { "v": "1.2400" } },
                { "d": "2026-10-31", "FXUSDCAD": { "v": "" } },
                { "d": "2026-11-01" }
            ]
        }
        """;

    private static readonly DateOnly Start = new(2026, 10, 26);
    private static readonly DateOnly End = new(2026, 10, 31);

    private static BankOfCanadaFetcher Fetcher(StubHttpHandler handler) => new(new HttpClient(handler));

    [Fact]
    public async Task Fetch_ParsesTheObservationsAndSkipsMissingValues() {
        StubHttpHandler handler = new StubHttpHandler().Respond("FXUSDCAD", HttpStatusCode.OK, UsdSample);

        Result<IReadOnlyList<FxRateRow>> result = await Fetcher(handler).Fetch(new List<string> { "USD" }, Start, End, CancellationToken.None);

        Assert.True(result.IsSuccess, result.ErrorMessage);
        Assert.Equal(new List<FxRateRow> {
            new(new DateOnly(2026, 10, 29), "USD", "CAD", 1.2345m, "boc"),
            new(new DateOnly(2026, 10, 30), "USD", "CAD", 1.2400m, "boc"),
        }, result.Value);
    }

    [Fact]
    public async Task Fetch_AsksForEachCurrencysSeriesAndRange() {
        StubHttpHandler handler = new StubHttpHandler()
            .Respond("FXUSDCAD", HttpStatusCode.OK, UsdSample)
            .Respond("FXEURCAD", HttpStatusCode.OK, UsdSample.Replace("USD", "EUR"));

        Result<IReadOnlyList<FxRateRow>> result = await Fetcher(handler).Fetch(new List<string> { "USD", "EUR" }, Start, End, CancellationToken.None);

        Assert.Equal(4, result.Value!.Count);
        Assert.Equal(new List<string> {
            "https://www.bankofcanada.ca/valet/observations/FXUSDCAD/json?start_date=2026-10-26&end_date=2026-10-31",
            "https://www.bankofcanada.ca/valet/observations/FXEURCAD/json?start_date=2026-10-26&end_date=2026-10-31",
        }, handler.RequestedUrls);
    }

    [Fact]
    public async Task Fetch_WithNoObservations_IsAnEmptySuccess() {
        StubHttpHandler handler = new StubHttpHandler().Respond("FXUSDCAD", HttpStatusCode.OK, """{"observations": []}""");

        Result<IReadOnlyList<FxRateRow>> result = await Fetcher(handler).Fetch(new List<string> { "USD" }, Start, End, CancellationToken.None);

        Assert.True(result.IsSuccess);
        Assert.Empty(result.Value!);
    }

    [Fact]
    public async Task Fetch_WithAnErrorStatus_FailsNamingTheCurrency() {
        StubHttpHandler handler = new StubHttpHandler().Respond("FXKRWCAD", HttpStatusCode.NotFound, """{"message": "Series FXKRWCAD not found."}""");

        Result<IReadOnlyList<FxRateRow>> result = await Fetcher(handler).Fetch(new List<string> { "KRW" }, Start, End, CancellationToken.None);

        Assert.Equal(ErrorCodes.FetchFailed, result.ErrorCode);
        Assert.Contains("KRW", result.ErrorMessage);
        Assert.Contains("404", result.ErrorMessage);
    }

    [Theory]
    [InlineData("not json")]
    [InlineData("""{"observations": [{"d": "2026-10-30", "FXUSDCAD": {"v": "1,23"}}]}""")]
    [InlineData("""{"observations": [{"d": "30/10/2026", "FXUSDCAD": {"v": "1.23"}}]}""")]
    [InlineData("""{"observations": [{"d": "2026-10-30", "FXUSDCAD": {"v": "-1.23"}}]}""")]
    [InlineData("""{"terms": {}}""")]
    public async Task Fetch_WithAMalformedBody_Fails(string body) {
        StubHttpHandler handler = new StubHttpHandler().Respond("FXUSDCAD", HttpStatusCode.OK, body);

        Result<IReadOnlyList<FxRateRow>> result = await Fetcher(handler).Fetch(new List<string> { "USD" }, Start, End, CancellationToken.None);

        Assert.Equal(ErrorCodes.FetchFailed, result.ErrorCode);
    }

    [Fact]
    public async Task Fetch_WhenTheRequestThrows_Fails() {
        StubHttpHandler handler = new StubHttpHandler().Throw("FXUSDCAD", new HttpRequestException("connection refused"));

        Result<IReadOnlyList<FxRateRow>> result = await Fetcher(handler).Fetch(new List<string> { "USD" }, Start, End, CancellationToken.None);

        Assert.Equal(ErrorCodes.FetchFailed, result.ErrorCode);
        Assert.Contains("connection refused", result.ErrorMessage);
    }

    [Fact]
    public async Task Fetch_WhenCancelled_Throws() {
        using CancellationTokenSource cancelled = new();
        cancelled.Cancel();

        await Assert.ThrowsAnyAsync<OperationCanceledException>(
            () => Fetcher(new StubHttpHandler()).Fetch(new List<string> { "USD" }, Start, End, cancelled.Token));
    }

    [Theory]
    [InlineData("usd")]
    [InlineData("CAD")]
    public async Task Fetch_WithAnInvalidCurrency_FailsWithoutARequest(string currency) {
        StubHttpHandler handler = new();

        Result<IReadOnlyList<FxRateRow>> result = await Fetcher(handler).Fetch(new List<string> { currency }, Start, End, CancellationToken.None);

        Assert.Equal(ErrorCodes.InvalidInput, result.ErrorCode);
        Assert.Empty(handler.RequestedUrls);
    }

    [Fact]
    public async Task Fetch_WithTheRangeReversed_FailsWithoutARequest() {
        StubHttpHandler handler = new();

        Result<IReadOnlyList<FxRateRow>> result = await Fetcher(handler).Fetch(new List<string> { "USD" }, End, Start, CancellationToken.None);

        Assert.Equal(ErrorCodes.InvalidInput, result.ErrorCode);
        Assert.Empty(handler.RequestedUrls);
    }
}
