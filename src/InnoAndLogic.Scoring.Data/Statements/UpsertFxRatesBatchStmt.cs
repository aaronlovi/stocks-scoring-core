using System.Collections.Generic;
using InnoAndLogic.Persistence.Statements.Postgres;
using InnoAndLogic.Scoring.Data.Fx;
using Npgsql;
using NpgsqlTypes;

namespace InnoAndLogic.Scoring.Data.Statements;

/// <summary>
/// Inserts rates, one batched command per row, in one roundtrip (LLD 10.3). Published rates are not restated, so a row
/// already stored is left as it is (<c>ON CONFLICT DO NOTHING</c>) and reads stay repeatable; the rows affected are the
/// rows inserted.
/// </summary>
internal sealed class UpsertFxRatesBatchStmt : PostgresNonQueryBatchedDbStmtBase {
    internal const string Sql =
        "INSERT INTO " + SharedSchemaMigrations.SchemaName + ".fx_rates (rate_date, base_currency, quote_currency, rate, source) " +
        "VALUES (@rate_date, @base_currency, @quote_currency, @rate, @source) ON CONFLICT DO NOTHING";

    /// <param name="rows">Validated rows.</param>
    internal UpsertFxRatesBatchStmt(IReadOnlyList<FxRateRow> rows) : base(nameof(UpsertFxRatesBatchStmt)) {
        foreach (FxRateRow row in rows) {
            AddCommandToBatch(Sql, new List<NpgsqlParameter> {
                new("rate_date", NpgsqlDbType.Date) { Value = row.RateDate },
                new("base_currency", NpgsqlDbType.Char) { Value = row.BaseCurrency },
                new("quote_currency", NpgsqlDbType.Char) { Value = row.QuoteCurrency },
                new("rate", NpgsqlDbType.Numeric) { Value = row.Rate },
                new("source", NpgsqlDbType.Varchar) { Value = row.Source },
            });
            CommandCount++;
        }
    }

    /// <summary>The number of commands in the batch.</summary>
    internal int CommandCount { get; }
}
