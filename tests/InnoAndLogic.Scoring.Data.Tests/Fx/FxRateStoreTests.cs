using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using InnoAndLogic.Scoring.Data.Fx;
using InnoAndLogic.Scoring.Rules.Common;
using Npgsql;
using Xunit;

namespace InnoAndLogic.Scoring.Data.Tests.Fx;

public class FxRateStoreTests {
    private static readonly NpgsqlDataSource Unreachable = NpgsqlDataSource.Create("Host=unreachable.invalid;Database=none");

    public static TheoryData<FxRateRow> InvalidRows() => new() {
        new FxRateRow(new DateOnly(2026, 10, 30), "usd", "CAD", 1.4m, "boc"),
        new FxRateRow(new DateOnly(2026, 10, 30), "USD", "CA", 1.4m, "boc"),
        new FxRateRow(new DateOnly(2026, 10, 30), "USD", "CAD", 0m, "boc"),
        new FxRateRow(new DateOnly(2026, 10, 30), "USD", "CAD", 1.4m, "someone"),
        new FxRateRow(new DateOnly(2026, 10, 30), "USD", "USD", 1m, "boc"),
    };

    [Theory]
    [MemberData(nameof(InvalidRows))]
    public async Task Upsert_WithAnInvalidRow_FailsWithoutConnecting(FxRateRow row) {
        Result<int> result = await new FxRateStore(Unreachable).Upsert(new List<FxRateRow> { row }, CancellationToken.None);

        Assert.Equal(ErrorCodes.InvalidInput, result.ErrorCode);
    }

    [Fact]
    public async Task Upsert_WithNoRows_StoresNothingWithoutConnecting() {
        Result<int> result = await new FxRateStore(Unreachable).Upsert(new List<FxRateRow>(), CancellationToken.None);

        Assert.Equal(0, result.Value);
    }

    [Fact]
    public async Task Upsert_WhenTheDatabaseFails_IsFxUnavailable() {
        List<FxRateRow> rows = new() { new(new DateOnly(2026, 10, 30), "USD", "CAD", 1.4m, "boc") };

        Result<int> result = await new FxRateStore(Unreachable).Upsert(rows, CancellationToken.None);

        Assert.Equal(ErrorCodes.FxUnavailable, result.ErrorCode);
    }
}
