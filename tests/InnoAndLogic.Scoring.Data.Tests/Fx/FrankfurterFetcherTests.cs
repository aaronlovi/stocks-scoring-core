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

public class FrankfurterFetcherTests {
    // The v2 rates format (captured 2026-11-29), with synthetic values.
    private const string Sample = """
        [{"date":"2026-10-29","base":"CAD","quote":"EUR","rate":0.6123},{"date":"2026-10-29","base":"CAD","quote":"USD","rate":0.7012},
         {"date":"2026-10-30","base":"CAD","quote":"EUR","rate":0.6150}]
        """;

    private static readonly DateOnly Start = new(2026, 10, 26);
    private static readonly DateOnly End = new(2026, 10, 30);

    private static FrankfurterFetcher Fetcher(StubHttpHandler handler) => new(new HttpClient(handler));

    [Fact]
    public async Task Fetch_ReturnsTheRowsAsPublished() {
        StubHttpHandler handler = new StubHttpHandler().Respond("api.frankfurter.dev", HttpStatusCode.OK, Sample);

        Result<IReadOnlyList<FxRateRow>> result = await Fetcher(handler).Fetch(new List<string> { "EUR", "USD" }, Start, End, CancellationToken.None);

        Assert.True(result.IsSuccess, result.ErrorMessage);
        Assert.Equal(new List<FxRateRow> {
            new(new DateOnly(2026, 10, 29), "CAD", "EUR", 0.6123m, "frankfurter-ecb"),
            new(new DateOnly(2026, 10, 29), "CAD", "USD", 0.7012m, "frankfurter-ecb"),
            new(new DateOnly(2026, 10, 30), "CAD", "EUR", 0.6150m, "frankfurter-ecb"),
        }, result.Value);
    }

    [Fact]
    public async Task Fetch_AsksOnceForEveryCurrencyAgainstCadFromTheEcb() {
        StubHttpHandler handler = new StubHttpHandler().Respond("api.frankfurter.dev", HttpStatusCode.OK, "[]");

        await Fetcher(handler).Fetch(new List<string> { "EUR", "USD" }, Start, End, CancellationToken.None);

        Assert.Equal(new List<string> {
            "https://api.frankfurter.dev/v2/rates?from=2026-10-26&to=2026-10-30&base=cad&quotes=EUR,USD&providers=ecb",
        }, handler.RequestedUrls);
    }

    [Fact]
    public async Task Fetch_LeavesOutRowsForCurrenciesNotAskedFor() {
        StubHttpHandler handler = new StubHttpHandler().Respond("api.frankfurter.dev", HttpStatusCode.OK, Sample);

        Result<IReadOnlyList<FxRateRow>> result = await Fetcher(handler).Fetch(new List<string> { "EUR" }, Start, End, CancellationToken.None);

        Assert.Equal(2, result.Value!.Count);
    }

    [Theory]
    [InlineData("{\"rates\": {}}")]
    [InlineData("[{\"date\":\"2026-10-29\",\"base\":\"EUR\",\"quote\":\"CAD\",\"rate\":1.6}]")]
    [InlineData("[{\"date\":\"2026-10-29\",\"base\":\"CAD\",\"quote\":\"EUR\",\"rate\":0}]")]
    [InlineData("[{\"date\":\"2026-10-29\",\"base\":\"CAD\",\"quote\":\"EUR\"}]")]
    [InlineData("nope")]
    public async Task Fetch_WithAMalformedBody_Fails(string body) {
        StubHttpHandler handler = new StubHttpHandler().Respond("api.frankfurter.dev", HttpStatusCode.OK, body);

        Result<IReadOnlyList<FxRateRow>> result = await Fetcher(handler).Fetch(new List<string> { "EUR" }, Start, End, CancellationToken.None);

        Assert.Equal(ErrorCodes.FetchFailed, result.ErrorCode);
    }

    [Fact]
    public async Task Fetch_WithAnErrorStatus_Fails() {
        StubHttpHandler handler = new StubHttpHandler().Respond("api.frankfurter.dev", HttpStatusCode.ServiceUnavailable, "{}");

        Result<IReadOnlyList<FxRateRow>> result = await Fetcher(handler).Fetch(new List<string> { "EUR" }, Start, End, CancellationToken.None);

        Assert.Equal(ErrorCodes.FetchFailed, result.ErrorCode);
        Assert.Contains("503", result.ErrorMessage);
    }

    [Fact]
    public async Task Fetch_WithNoCurrencies_IsAnEmptySuccessWithoutARequest() {
        StubHttpHandler handler = new();

        Result<IReadOnlyList<FxRateRow>> result = await Fetcher(handler).Fetch(new List<string>(), Start, End, CancellationToken.None);

        Assert.True(result.IsSuccess);
        Assert.Empty(handler.RequestedUrls);
    }
}
