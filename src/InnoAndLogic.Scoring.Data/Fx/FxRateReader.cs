using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using InnoAndLogic.Scoring.Data.Statements;
using InnoAndLogic.Scoring.Rules.Common;
using InnoAndLogic.Scoring.Rules.Input;
using Npgsql;

namespace InnoAndLogic.Scoring.Data.Fx;

/// <summary>
/// The FX reader (LLD 10.2). Services build it on an <see cref="NpgsqlDataSource"/> (a connection per read); tsx-ops
/// builds it on its own open connection and transaction, so the rates come from the same snapshot as its other reads.
/// Malformed currency codes fail as <see cref="ErrorCodes.InvalidInput"/> before any connection; a database error is
/// <see cref="ErrorCodes.FxUnavailable"/>; a missing rate is not an error.
/// </summary>
public sealed class FxRateReader : IFxRateReader {
    private readonly NpgsqlDataSource? _dataSource;
    private readonly NpgsqlConnection? _connection;
    private readonly NpgsqlTransaction? _transaction;
    private readonly int _maxLagDays;

    /// <param name="dataSource">Where each read opens its connection.</param>
    /// <param name="maxLagDays">The evaluation rules' <c>MaxFxRateLagDays</c>, so the reader and Evaluate agree.</param>
    public FxRateReader(NpgsqlDataSource dataSource, int maxLagDays) {
        ArgumentNullException.ThrowIfNull(dataSource);
        _dataSource = dataSource;
        _maxLagDays = ValidLag(maxLagDays);
    }

    /// <param name="connection">An open connection, owned by the caller.</param>
    /// <param name="transaction">Its open transaction, or null.</param>
    /// <param name="maxLagDays">The evaluation rules' <c>MaxFxRateLagDays</c>.</param>
    public FxRateReader(NpgsqlConnection connection, NpgsqlTransaction? transaction, int maxLagDays) {
        ArgumentNullException.ThrowIfNull(connection);
        _connection = connection;
        _transaction = transaction;
        _maxLagDays = ValidLag(maxLagDays);
    }

    /// <inheritdoc />
    public async Task<Result<FxConversion?>> GetScoringRate(string from, string to, DateOnly scoringDate, CancellationToken ct) {
        Result<IFxRateSnapshot> snapshot = await LoadForScoringDate(new List<string> { from, to }, scoringDate, ct);
        if (snapshot.IsFailure)
            return Result<FxConversion?>.Failure(snapshot.ErrorCode, snapshot.ErrorMessage);
        return Result<FxConversion?>.Success(snapshot.Value!.Get(from, to));
    }

    /// <inheritdoc />
    public async Task<Result<IFxRateSnapshot>> LoadForScoringDate(IReadOnlyList<string> currencies, DateOnly scoringDate, CancellationToken ct) {
        ArgumentNullException.ThrowIfNull(currencies);
        foreach (string currency in currencies) {
            if (!CurrencyCode.IsValid(currency))
                return Result<IFxRateSnapshot>.Failure(ErrorCodes.InvalidInput, $"'{currency}' is not a currency code");
        }

        DateOnly target = MonthEnd.Target(scoringDate);
        GetFxRatesStmt stmt = new(currencies, target, _maxLagDays, _transaction);
        if (stmt.Currencies.Length == 0)
            return Result<IFxRateSnapshot>.Success(FxRateSnapshot.Create(target, _maxLagDays, Array.Empty<FxRateRow>()));

        Result read = await Read(stmt, ct);
        if (read.IsFailure)
            return Result<IFxRateSnapshot>.Failure(read.ErrorCode, read.ErrorMessage);
        return Result<IFxRateSnapshot>.Success(FxRateSnapshot.Create(target, _maxLagDays, stmt.Rows));
    }

    private async Task<Result> Read(GetFxRatesStmt stmt, CancellationToken ct) {
        try {
            if (_connection is not null)
                return Map(await stmt.Execute(_connection, ct));
            await using NpgsqlConnection connection = await _dataSource!.OpenConnectionAsync(ct);
            return Map(await stmt.Execute(connection, ct));
        } catch (Exception error) when (error is not OperationCanceledException) {
            return Result.Failure(ErrorCodes.FxUnavailable, $"fx_rates read failed: {error.Message}");
        }
    }

    private static Result Map(InnoAndLogic.Shared.Result result) =>
        result.IsSuccess ? Result.Success : Result.Failure(ErrorCodes.FxUnavailable, $"fx_rates read failed: {result.ErrorMessage}");

    private static int ValidLag(int maxLagDays) =>
        maxLagDays >= 0 ? maxLagDays : throw new ArgumentOutOfRangeException(nameof(maxLagDays), maxLagDays, "The lag can't be negative.");
}
