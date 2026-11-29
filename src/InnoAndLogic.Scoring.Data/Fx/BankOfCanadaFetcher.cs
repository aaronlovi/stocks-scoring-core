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
/// The Bank of Canada's Valet API (LLD 10.3): one request per currency for its daily series <c>FX{CCY}CAD</c>, rows
/// X → CAD. The rates are the Bank of Canada's, and consumers must say so where they show them.
/// </summary>
public sealed class BankOfCanadaFetcher : IFxRateFetcher {
    internal const string UrlFormat = "https://www.bankofcanada.ca/valet/observations/FX{0}CAD/json?start_date={1}&end_date={2}";

    private readonly HttpClient _httpClient;

    /// <param name="httpClient">The consumer's client, with its own timeout and handler.</param>
    public BankOfCanadaFetcher(HttpClient httpClient) {
        ArgumentNullException.ThrowIfNull(httpClient);
        _httpClient = httpClient;
    }

    /// <inheritdoc />
    public string Source => FxSources.BankOfCanada;

    /// <inheritdoc />
    public async Task<Result<IReadOnlyList<FxRateRow>>> Fetch(IReadOnlyList<string> currencies, DateOnly start, DateOnly end, CancellationToken ct) {
        Result valid = FxFetching.ValidateRequest(currencies, start, end);
        if (valid.IsFailure)
            return Result<IReadOnlyList<FxRateRow>>.Failure(valid.ErrorCode, valid.ErrorMessage);

        List<FxRateRow> rows = new();
        foreach (string currency in currencies) {
            string label = $"Bank of Canada {currency}";
            string url = string.Format(CultureInfo.InvariantCulture, UrlFormat, currency, FxFetching.Iso(start), FxFetching.Iso(end));
            Result<JsonDocument> response = await FxFetching.GetJson(_httpClient, url, label, ct);
            if (response.IsFailure)
                return Result<IReadOnlyList<FxRateRow>>.Failure(response.ErrorCode, response.ErrorMessage);
            using JsonDocument document = response.Value!;
            Result<IReadOnlyList<FxRateRow>> parsed = Parse(document.RootElement, currency, label);
            if (parsed.IsFailure)
                return parsed;
            rows.AddRange(parsed.Value!);
        }
        return Result<IReadOnlyList<FxRateRow>>.Success(rows);
    }

    /// <summary>
    /// <c>observations[].d</c> and <c>observations[].FX{CCY}CAD.v</c>, a string in the invariant culture; an
    /// observation without a value is skipped; anything else unexpected fails the currency.
    /// </summary>
    internal static Result<IReadOnlyList<FxRateRow>> Parse(JsonElement root, string currency, string label) {
        if (root.ValueKind != JsonValueKind.Object || !root.TryGetProperty("observations", out JsonElement observations)
            || observations.ValueKind != JsonValueKind.Array)
            return FxFetching.Malformed(label, "no observations array");

        string series = $"FX{currency}CAD";
        List<FxRateRow> rows = new();
        foreach (JsonElement observation in observations.EnumerateArray()) {
            if (observation.ValueKind != JsonValueKind.Object || !observation.TryGetProperty("d", out JsonElement dateElement)
                || !FxFetching.TryParseDate(dateElement.GetString(), out DateOnly date))
                return FxFetching.Malformed(label, "an observation without a yyyy-MM-dd date");
            if (!observation.TryGetProperty(series, out JsonElement value) || !value.TryGetProperty("v", out JsonElement rateElement))
                continue;
            string? rateText = rateElement.GetString();
            if (string.IsNullOrEmpty(rateText))
                continue;
            if (!decimal.TryParse(rateText, NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture, out decimal rate) || rate <= 0m)
                return FxFetching.Malformed(label, $"the rate '{rateText}' on {FxFetching.Iso(date)}");
            rows.Add(new FxRateRow(date, currency, FxSources.PivotCurrency, rate, FxSources.BankOfCanada));
        }
        return Result<IReadOnlyList<FxRateRow>>.Success(rows);
    }
}
