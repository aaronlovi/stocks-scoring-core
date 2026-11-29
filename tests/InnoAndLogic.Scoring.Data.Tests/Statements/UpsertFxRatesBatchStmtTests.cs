using System;
using System.Collections.Generic;
using InnoAndLogic.Scoring.Data.Fx;
using InnoAndLogic.Scoring.Data.Statements;
using Xunit;

namespace InnoAndLogic.Scoring.Data.Tests.Statements;

public class UpsertFxRatesBatchStmtTests {
    [Fact]
    public void Sql_InsertsAndKeepsTheFirstStoredValue() {
        Assert.Equal(
            "INSERT INTO scoring_shared.fx_rates (rate_date, base_currency, quote_currency, rate, source) " +
            "VALUES (@rate_date, @base_currency, @quote_currency, @rate, @source) ON CONFLICT DO NOTHING",
            UpsertFxRatesBatchStmt.Sql);
    }

    [Fact]
    public void Constructor_AddsOneCommandPerRow() {
        List<FxRateRow> rows = new() {
            new(new DateOnly(2026, 10, 29), "USD", "CAD", 1.4m, "boc"),
            new(new DateOnly(2026, 10, 30), "USD", "CAD", 1.41m, "boc"),
        };

        Assert.Equal(2, new UpsertFxRatesBatchStmt(rows).CommandCount);
    }
}
