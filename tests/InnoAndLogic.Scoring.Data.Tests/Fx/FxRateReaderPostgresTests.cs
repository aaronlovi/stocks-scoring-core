using System;
using System.Collections.Generic;
using System.Data;
using System.Threading;
using System.Threading.Tasks;
using InnoAndLogic.Scoring.Data.Fx;
using InnoAndLogic.Scoring.Data.Tests.Support;
using InnoAndLogic.Scoring.Rules.Common;
using InnoAndLogic.Scoring.Rules.Input;
using Microsoft.Extensions.Logging.Abstractions;
using Npgsql;
using Xunit;

namespace InnoAndLogic.Scoring.Data.Tests.Fx;

/// <summary>Against a scratch Postgres (opt-in): rows are written in a transaction and rolled back.</summary>
public class FxRateReaderPostgresTests {
    private static readonly DateOnly ScoringDate = new(1999, 11, 15);   // target 1999-10-31, far from real rates

    private static async Task<NpgsqlConnection> OpenMigrated() {
        string connectionString = PostgresFactAttribute.ConnectionString!;
        SharedSchemaMigrations.Up(NullLoggerFactory.Instance, connectionString);
        NpgsqlConnection connection = new(connectionString);
        await connection.OpenAsync();
        return connection;
    }

    private static async Task Insert(NpgsqlConnection connection, NpgsqlTransaction transaction, string date, string baseCurrency, string quoteCurrency, decimal rate, string source) {
        await using NpgsqlCommand insert = new(
            "INSERT INTO scoring_shared.fx_rates (rate_date, base_currency, quote_currency, rate, source) VALUES (@d, @b, @q, @r, @s)",
            connection, transaction);
        insert.Parameters.AddWithValue("d", DateOnly.Parse(date));
        insert.Parameters.AddWithValue("b", baseCurrency);
        insert.Parameters.AddWithValue("q", quoteCurrency);
        insert.Parameters.AddWithValue("r", rate);
        insert.Parameters.AddWithValue("s", source);
        await insert.ExecuteNonQueryAsync();
    }

    [PostgresFact]
    public async Task LoadForScoringDate_ReadsTheMonthEndRatesInsideATransaction() {
        await using NpgsqlConnection connection = await OpenMigrated();
        await using NpgsqlTransaction transaction = await connection.BeginTransactionAsync(IsolationLevel.RepeatableRead);
        await Insert(connection, transaction, "1999-10-29", "USD", "CAD", 1.47m, "boc");
        await Insert(connection, transaction, "1999-10-22", "USD", "CAD", 1.40m, "boc");             // older, same window: not the latest
        await Insert(connection, transaction, "1999-10-29", "CAD", "EUR", 0.64m, "frankfurter-ecb");
        await Insert(connection, transaction, "1999-10-20", "CAD", "GBP", 0.41m, "frankfurter-ecb"); // 11 days old: outside the lag
        await Insert(connection, transaction, "1999-11-01", "AUD", "CAD", 0.95m, "boc");             // after the target

        FxRateReader reader = new(connection, transaction, maxLagDays: 7);
        Result<IFxRateSnapshot> result = await reader.LoadForScoringDate(new List<string> { "USD", "EUR", "GBP", "AUD", "CAD" }, ScoringDate, CancellationToken.None);

        Assert.True(result.IsSuccess, result.ErrorMessage);
        IFxRateSnapshot snapshot = result.Value!;
        Assert.Equal(new DateOnly(1999, 10, 31), snapshot.Target);
        Assert.Equal(1.47m, snapshot.Get("USD", "CAD")!.Rate);
        Assert.Equal(1m / 0.64m, snapshot.Get("EUR", "CAD")!.Rate);
        Assert.Null(snapshot.Get("GBP", "CAD"));
        Assert.Null(snapshot.Get("AUD", "CAD"));
        FxConversion? eurToUsd = snapshot.Get("EUR", "USD");
        Assert.Equal(1m / 0.64m / 1.47m, eurToUsd!.Rate);

        await transaction.RollbackAsync();
    }

    [PostgresFact]
    public async Task GetScoringRate_ReadsOnePair() {
        await using NpgsqlConnection connection = await OpenMigrated();
        await using NpgsqlTransaction transaction = await connection.BeginTransactionAsync();
        await Insert(connection, transaction, "1999-10-29", "USD", "CAD", 1.47m, "boc");

        FxRateReader reader = new(connection, transaction, maxLagDays: 7);
        Result<FxConversion?> usd = await reader.GetScoringRate("USD", "CAD", ScoringDate, CancellationToken.None);
        Result<FxConversion?> eur = await reader.GetScoringRate("EUR", "CAD", ScoringDate, CancellationToken.None);

        Assert.Equal(new FxConversion(1.47m, new DateOnly(1999, 10, 29), "boc"), usd.Value);
        Assert.True(eur.IsSuccess);
        Assert.Null(eur.Value);

        await transaction.RollbackAsync();
    }

    [PostgresFact]
    public async Task Store_InsertsNewRowsAndKeepsTheFirstStoredValue() {
        string connectionString = PostgresFactAttribute.ConnectionString!;
        SharedSchemaMigrations.Up(NullLoggerFactory.Instance, connectionString);
        await using NpgsqlDataSource dataSource = NpgsqlDataSource.Create(connectionString);
        FxRateStore store = new(dataSource);
        List<FxRateRow> first = new() {
            new(new DateOnly(1999, 10, 28), "USD", "CAD", 1.46m, "boc"),
            new(new DateOnly(1999, 10, 29), "USD", "CAD", 1.47m, "boc"),
        };
        List<FxRateRow> again = new() {
            new(new DateOnly(1999, 10, 29), "USD", "CAD", 9.99m, "boc"),   // a restatement: ignored
            new(new DateOnly(1999, 10, 29), "CAD", "EUR", 0.64m, "frankfurter-ecb"),
        };

        try {
            Result<int> inserted = await store.Upsert(first, CancellationToken.None);
            Result<int> insertedAgain = await store.Upsert(again, CancellationToken.None);

            Assert.Equal(2, inserted.Value);
            Assert.Equal(1, insertedAgain.Value);
            Result<FxConversion?> usd = await new FxRateReader(dataSource, maxLagDays: 7).GetScoringRate("USD", "CAD", ScoringDate, CancellationToken.None);
            Assert.Equal(1.47m, usd.Value!.Rate);
        } finally {
            await using NpgsqlCommand cleanUp = dataSource.CreateCommand("DELETE FROM scoring_shared.fx_rates WHERE rate_date < '2000-01-01'");
            await cleanUp.ExecuteNonQueryAsync();
        }
    }

    [PostgresFact]
    public async Task Store_SplitsALargeUpsertIntoBatches() {
        string connectionString = PostgresFactAttribute.ConnectionString!;
        SharedSchemaMigrations.Up(NullLoggerFactory.Instance, connectionString);
        await using NpgsqlDataSource dataSource = NpgsqlDataSource.Create(connectionString);
        List<FxRateRow> rows = new();
        for (int day = 0; day < 2500; day++)
            rows.Add(new FxRateRow(new DateOnly(1980, 1, 1).AddDays(day), "USD", "CAD", 1m + day / 10000m, "boc"));

        try {
            Result<int> inserted = await new FxRateStore(dataSource).Upsert(rows, CancellationToken.None);

            Assert.Equal(2500, inserted.Value);
            await using NpgsqlCommand count = dataSource.CreateCommand("SELECT count(*) FROM scoring_shared.fx_rates WHERE rate_date < '1990-01-01'");
            Assert.Equal(2500L, (long)(await count.ExecuteScalarAsync())!);
        } finally {
            await using NpgsqlCommand cleanUp = dataSource.CreateCommand("DELETE FROM scoring_shared.fx_rates WHERE rate_date < '1990-01-01'");
            await cleanUp.ExecuteNonQueryAsync();
        }
    }
}
