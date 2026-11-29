using System;
using System.Text.Json;
using System.Text.Json.Serialization;
using InnoAndLogic.Scoring.Rules.Common;

namespace InnoAndLogic.Scoring.Rules.Aggregation;

/// <summary>
/// The stored form of stage 1's figures (LLD 6.8), with options fixed here so a consumer's settings can't change what is
/// written or read: the default property names (as both consumers stored them before v1.2.0), names matched without
/// case on read, unknown fields skipped. Enums are written by name through their own converters.
/// </summary>
public static class CompanyFiguresJson {
    private static readonly JsonSerializerOptions Options = CreateOptions();

    /// <summary>The figures as JSON.</summary>
    public static string Serialize(CompanyFigures figures) {
        ArgumentNullException.ThrowIfNull(figures);
        return JsonSerializer.Serialize(figures, Options);
    }

    /// <summary>
    /// Figures read from <paramref name="json"/>: <see cref="ErrorCodes.UnreadableFigures"/> when it isn't a JSON object
    /// of their shape, <see cref="ErrorCodes.UnknownFiguresVersion"/> when written by another figures version.
    /// </summary>
    public static Result<CompanyFigures> Deserialize(string json) {
        ArgumentNullException.ThrowIfNull(json);
        return CheckVersion(Read<CompanyFigures>(() => JsonSerializer.Deserialize<CompanyFigures>(json, Options), "figures"));
    }

    /// <summary>
    /// Figures read from <paramref name="element"/>, for a consumer that keeps them inside a larger document: as
    /// <see cref="Deserialize(string)"/>, with the same failures.
    /// </summary>
    public static Result<CompanyFigures> Deserialize(JsonElement element) =>
        CheckVersion(Read<CompanyFigures>(() => element.Deserialize<CompanyFigures>(Options), "figures"));

    private static Result<CompanyFigures> CheckVersion(Result<CompanyFigures> read) {
        if (read.IsFailure)
            return read;
        CompanyFigures figures = read.Value!;
        if (figures.Version != CompanyFigures.CurrentVersion)
            return Result<CompanyFigures>.Failure(ErrorCodes.UnknownFiguresVersion,
                $"figures version {figures.Version}; this package reads version {CompanyFigures.CurrentVersion}");
        return read;
    }

    /// <summary>The financial scorecard figures alone as JSON, for a consumer that stores them apart.</summary>
    public static string SerializeFinancial(FinancialFigures financial) {
        ArgumentNullException.ThrowIfNull(financial);
        return JsonSerializer.Serialize(financial, Options);
    }

    /// <summary>Financial figures read from <paramref name="json"/>; <see cref="ErrorCodes.UnreadableFigures"/> when it isn't a JSON object of their shape.</summary>
    public static Result<FinancialFigures> DeserializeFinancial(string json) {
        ArgumentNullException.ThrowIfNull(json);
        return Read<FinancialFigures>(() => JsonSerializer.Deserialize<FinancialFigures>(json, Options), "financial figures");
    }

    /// <summary>
    /// Puts the fixed form on a <see cref="CompanyFigures"/> property inside a consumer's own document, whatever options
    /// the consumer serializes that document with: <c>[JsonConverter(typeof(CompanyFiguresJson.Converter))]</c>. Reading
    /// doesn't check the version: <see cref="Evaluation.Evaluator.Evaluate"/> does.
    /// </summary>
    public sealed class Converter : JsonConverter<CompanyFigures> {
        /// <inheritdoc/>
        public override CompanyFigures? Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options) =>
            JsonSerializer.Deserialize<CompanyFigures>(ref reader, Options);

        /// <inheritdoc/>
        public override void Write(Utf8JsonWriter writer, CompanyFigures value, JsonSerializerOptions options) =>
            JsonSerializer.Serialize(writer, value, Options);
    }

    private static Result<T> Read<T>(Func<T?> deserialize, string what) where T : class {
        T? value;
        try {
            value = deserialize();
        } catch (JsonException exception) {
            return Result<T>.Failure(ErrorCodes.UnreadableFigures, $"unreadable {what}: {exception.Message}");
        }
        return value is null
            ? Result<T>.Failure(ErrorCodes.UnreadableFigures, $"unreadable {what}: JSON null")
            : Result<T>.Success(value);
    }

    private static JsonSerializerOptions CreateOptions() {
        JsonSerializerOptions options = new() {
            PropertyNameCaseInsensitive = true,
            UnmappedMemberHandling = JsonUnmappedMemberHandling.Skip,
        };
        options.MakeReadOnly(populateMissingResolver: true);
        return options;
    }
}
