using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using InnoAndLogic.Scoring.Data.Statements;
using InnoAndLogic.Scoring.Rules.Common;
using Npgsql;

namespace InnoAndLogic.Scoring.Data.Fx;

/// <summary>
/// Stores rates in batches of up to <see cref="BatchSize"/> rows, each one roundtrip. Every row is checked before any
/// connection: codes, a rate &gt; 0, a known source and its direction against CAD.
/// </summary>
public sealed class FxRateStore : IFxRateStore {
    /// <summary>The most rows in one batch; a backfill of five years for eight currencies is about ten batches.</summary>
    public const int BatchSize = 1000;

    private readonly NpgsqlDataSource _dataSource;

    /// <param name="dataSource">Where each upsert opens its connection.</param>
    public FxRateStore(NpgsqlDataSource dataSource) {
        ArgumentNullException.ThrowIfNull(dataSource);
        _dataSource = dataSource;
    }

    /// <inheritdoc />
    public async Task<Result<int>> Upsert(IReadOnlyList<FxRateRow> rows, CancellationToken ct) {
        ArgumentNullException.ThrowIfNull(rows);
        foreach (FxRateRow row in rows) {
            Result valid = Validate(row);
            if (valid.IsFailure)
                return Result<int>.Failure(valid.ErrorCode, valid.ErrorMessage);
        }
        if (rows.Count == 0)
            return Result<int>.Success(0);

        try {
            await using NpgsqlConnection connection = await _dataSource.OpenConnectionAsync(ct);
            int inserted = 0;
            for (int offset = 0; offset < rows.Count; offset += BatchSize) {
                int batchCount = int.Min(BatchSize, rows.Count - offset);
                List<FxRateRow> batch = new(batchCount);
                for (int i = offset; i < offset + batchCount; i++)
                    batch.Add(rows[i]);
                UpsertFxRatesBatchStmt stmt = new(batch);
                InnoAndLogic.Shared.Result result = await stmt.Execute(connection, ct);
                if (result.IsFailure)
                    return Result<int>.Failure(ErrorCodes.FxUnavailable, $"fx_rates insert failed after {inserted} rows: {result.ErrorMessage}");
                inserted += stmt.NumRowsAffected;
            }
            return Result<int>.Success(inserted);
        } catch (Exception error) when (error is not OperationCanceledException) {
            return Result<int>.Failure(ErrorCodes.FxUnavailable, $"fx_rates insert failed: {error.Message}");
        }
    }

    /// <summary>A row as the table and the reader expect it: X → CAD from the Bank of Canada, CAD → X from Frankfurter.</summary>
    internal static Result Validate(FxRateRow row) {
        if (!CurrencyCode.IsValid(row.BaseCurrency) || !CurrencyCode.IsValid(row.QuoteCurrency))
            return Invalid(row, "a currency is not three upper-case letters");
        if (row.Rate <= 0m)
            return Invalid(row, "the rate is not positive");
        bool bankOfCanadaRow = row.Source == FxSources.BankOfCanada && row.QuoteCurrency == FxSources.PivotCurrency;
        bool frankfurterRow = row.Source == FxSources.Frankfurter && row.BaseCurrency == FxSources.PivotCurrency;
        if (!bankOfCanadaRow && !frankfurterRow)
            return Invalid(row, "the source is unknown or the pair isn't in its direction against CAD");
        if (row.BaseCurrency == row.QuoteCurrency)
            return Invalid(row, "the pair is one currency");
        return Result.Success;
    }

    private static Result Invalid(FxRateRow row, string reason) =>
        Result.Failure(ErrorCodes.InvalidInput, $"{row}: {reason}");
}
