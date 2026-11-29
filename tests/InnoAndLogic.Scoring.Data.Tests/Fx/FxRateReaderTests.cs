using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using InnoAndLogic.Scoring.Data.Fx;
using InnoAndLogic.Scoring.Rules.Common;
using InnoAndLogic.Scoring.Rules.Input;
using Npgsql;
using Xunit;

namespace InnoAndLogic.Scoring.Data.Tests.Fx;

/// <summary>Checks that need no database: the reader validates before it connects.</summary>
public class FxRateReaderTests {
    // Never connected to: every test here fails or returns before opening a connection.
    private static readonly NpgsqlDataSource Unreachable = NpgsqlDataSource.Create("Host=unreachable.invalid;Database=none");

    [Fact]
    public async Task LoadForScoringDate_WithAMalformedCurrency_FailsWithoutConnecting() {
        FxRateReader reader = new(Unreachable, maxLagDays: 7);

        Result<IFxRateSnapshot> result = await reader.LoadForScoringDate(new List<string> { "USD", "eur" }, new DateOnly(2026, 11, 28), CancellationToken.None);

        Assert.Equal(ErrorCodes.InvalidInput, result.ErrorCode);
        Assert.Contains("eur", result.ErrorMessage);
    }

    [Fact]
    public async Task LoadForScoringDate_WithOnlyCad_NeedsNoQuery() {
        FxRateReader reader = new(Unreachable, maxLagDays: 7);

        Result<IFxRateSnapshot> result = await reader.LoadForScoringDate(new List<string> { "CAD" }, new DateOnly(2026, 11, 28), CancellationToken.None);

        Assert.True(result.IsSuccess);
        Assert.Equal(new DateOnly(2026, 10, 31), result.Value!.Target);
        Assert.Equal(1m, result.Value.Get("CAD", "CAD")!.Rate);
    }

    [Fact]
    public async Task GetScoringRate_WithAMalformedCurrency_FailsWithoutConnecting() {
        FxRateReader reader = new(Unreachable, maxLagDays: 7);

        Result<FxConversion?> result = await reader.GetScoringRate("USD", "cad", new DateOnly(2026, 11, 28), CancellationToken.None);

        Assert.Equal(ErrorCodes.InvalidInput, result.ErrorCode);
    }

    [Fact]
    public async Task LoadForScoringDate_WhenTheDatabaseFails_IsFxUnavailable() {
        FxRateReader reader = new(Unreachable, maxLagDays: 7);

        Result<IFxRateSnapshot> result = await reader.LoadForScoringDate(new List<string> { "USD" }, new DateOnly(2026, 11, 28), CancellationToken.None);

        Assert.Equal(ErrorCodes.FxUnavailable, result.ErrorCode);
    }

    [Fact]
    public async Task LoadForScoringDate_WhenCancelled_ThrowsRatherThanFailing() {
        FxRateReader reader = new(Unreachable, maxLagDays: 7);
        using CancellationTokenSource cancelled = new();
        cancelled.Cancel();

        await Assert.ThrowsAnyAsync<OperationCanceledException>(
            () => reader.LoadForScoringDate(new List<string> { "USD" }, new DateOnly(2026, 11, 28), cancelled.Token));
    }

    [Fact]
    public void Constructor_WithANegativeLag_Throws() {
        Assert.Throws<ArgumentOutOfRangeException>(() => new FxRateReader(Unreachable, maxLagDays: -1));
    }

    [Fact]
    public void Constructor_WithNullArguments_Throws() {
        Assert.Throws<ArgumentNullException>(() => new FxRateReader((NpgsqlDataSource)null!, maxLagDays: 7));
        Assert.Throws<ArgumentNullException>(() => new FxRateReader((NpgsqlConnection)null!, null, maxLagDays: 7));
    }
}
