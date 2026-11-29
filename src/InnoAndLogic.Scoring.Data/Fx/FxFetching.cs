using System;
using System.Collections.Generic;
using System.Globalization;
using System.Net.Http;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using InnoAndLogic.Scoring.Rules.Common;

namespace InnoAndLogic.Scoring.Data.Fx;

/// <summary>What both fetchers and the refresher share: argument checks, the date format and the HTTP call.</summary>
internal static class FxFetching {
    internal const string DateFormat = "yyyy-MM-dd";

    /// <summary>Each currency a code other than CAD, and <paramref name="start"/> ≤ <paramref name="end"/>.</summary>
    internal static Result ValidateRequest(IReadOnlyList<string> currencies, DateOnly start, DateOnly end) {
        ArgumentNullException.ThrowIfNull(currencies);
        foreach (string currency in currencies) {
            if (!CurrencyCode.IsValid(currency))
                return Result.Failure(ErrorCodes.InvalidInput, $"'{currency}' is not a currency code");
            if (currency == FxSources.PivotCurrency)
                return Result.Failure(ErrorCodes.InvalidInput, "CAD is the pivot currency; it needs no rate");
        }
        if (start > end)
            return Result.Failure(ErrorCodes.InvalidInput, $"the start {Iso(start)} is after the end {Iso(end)}");
        return Result.Success;
    }

    internal static string Iso(DateOnly date) => date.ToString(DateFormat, CultureInfo.InvariantCulture);

    internal static bool TryParseDate(string? text, out DateOnly date) =>
        DateOnly.TryParseExact(text, DateFormat, CultureInfo.InvariantCulture, DateTimeStyles.None, out date);

    /// <summary>
    /// GETs <paramref name="url"/> and parses the body as JSON. A bad status, a request error, a timeout or malformed
    /// JSON is <see cref="ErrorCodes.FetchFailed"/>, labelled <paramref name="label"/>; cancelling <paramref name="ct"/> throws.
    /// </summary>
    internal static async Task<Result<JsonDocument>> GetJson(HttpClient httpClient, string url, string label, CancellationToken ct) {
        try {
            using HttpResponseMessage response = await httpClient.GetAsync(url, ct);
            if (!response.IsSuccessStatusCode)
                return Result<JsonDocument>.Failure(ErrorCodes.FetchFailed, $"{label}: HTTP {(int)response.StatusCode} {response.ReasonPhrase}");
            string body = await response.Content.ReadAsStringAsync(ct);
            return Result<JsonDocument>.Success(JsonDocument.Parse(body));
        } catch (OperationCanceledException) when (ct.IsCancellationRequested) {
            throw;
        } catch (Exception error) when (error is HttpRequestException or TaskCanceledException or JsonException) {
            return Result<JsonDocument>.Failure(ErrorCodes.FetchFailed, $"{label}: {error.Message}");
        }
    }

    internal static Result<IReadOnlyList<FxRateRow>> Malformed(string label, string detail) =>
        Result<IReadOnlyList<FxRateRow>>.Failure(ErrorCodes.FetchFailed, $"{label}: unexpected response, {detail}");
}
