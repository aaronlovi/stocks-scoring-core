using System;
using System.Collections.Generic;
using System.Globalization;
using System.Net.Http;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using InnoAndLogic.Scoring.Rules.Common;

namespace InnoAndLogic.Scoring.Data.Fx;

/// <summary>
/// The ECB's rates through Frankfurter v2 (LLD 10.3): one request for every currency, rows CAD → X as returned. The
/// fallback for a currency the Bank of Canada fails for.
/// </summary>
public sealed class FrankfurterFetcher : IFxRateFetcher {
    internal const string UrlFormat = "https://api.frankfurter.dev/v2/rates?from={0}&to={1}&base=cad&quotes={2}&providers=ecb";
    private const string Label = "Frankfurter";

    private readonly HttpClient _httpClient;

    /// <param name="httpClient">The consumer's client, with its own timeout and handler.</param>
    public FrankfurterFetcher(HttpClient httpClient) {
        ArgumentNullException.ThrowIfNull(httpClient);
        _httpClient = httpClient;
    }

    /// <inheritdoc />
    public string Source => FxSources.Frankfurter;

    /// <inheritdoc />
    public async Task<Result<IReadOnlyList<FxRateRow>>> Fetch(IReadOnlyList<string> currencies, DateOnly start, DateOnly end, CancellationToken ct) {
        Result valid = FxFetching.ValidateRequest(currencies, start, end);
        if (valid.IsFailure)
            return Result<IReadOnlyList<FxRateRow>>.Failure(valid.ErrorCode, valid.ErrorMessage);
        if (currencies.Count == 0)
            return Result<IReadOnlyList<FxRateRow>>.Success(Array.Empty<FxRateRow>());

        string url = string.Format(CultureInfo.InvariantCulture, UrlFormat, FxFetching.Iso(start), FxFetching.Iso(end), string.Join(",", currencies));
        Result<JsonDocument> response = await FxFetching.GetJson(_httpClient, url, Label, ct);
        if (response.IsFailure)
            return Result<IReadOnlyList<FxRateRow>>.Failure(response.ErrorCode, response.ErrorMessage);
        using JsonDocument document = response.Value!;
        return Parse(document.RootElement, currencies);
    }

    /// <summary>An array of <c>{date, base, quote, rate}</c>, base CAD; rows for other quotes are left out.</summary>
    internal static Result<IReadOnlyList<FxRateRow>> Parse(JsonElement root, IReadOnlyList<string> currencies) {
        if (root.ValueKind != JsonValueKind.Array)
            return FxFetching.Malformed(Label, "not an array of rates");

        HashSet<string> wanted = new(currencies, StringComparer.Ordinal);
        List<FxRateRow> rows = new();
        foreach (JsonElement item in root.EnumerateArray()) {
            if (item.ValueKind != JsonValueKind.Object
                || !item.TryGetProperty("date", out JsonElement dateElement) || !FxFetching.TryParseDate(dateElement.GetString(), out DateOnly date)
                || !item.TryGetProperty("base", out JsonElement baseElement) || baseElement.GetString() != FxSources.PivotCurrency
                || !item.TryGetProperty("quote", out JsonElement quoteElement) || quoteElement.GetString() is not string quote
                || !item.TryGetProperty("rate", out JsonElement rateElement) || rateElement.ValueKind != JsonValueKind.Number
                || !rateElement.TryGetDecimal(out decimal rate) || rate <= 0m)
                return FxFetching.Malformed(Label, $"the item {item.GetRawText()}");
            if (wanted.Contains(quote))
                rows.Add(new FxRateRow(date, FxSources.PivotCurrency, quote, rate, FxSources.Frankfurter));
        }
        return Result<IReadOnlyList<FxRateRow>>.Success(rows);
    }
}
