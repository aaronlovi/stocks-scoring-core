using System;
using System.Collections.Generic;
using InnoAndLogic.Scoring.Data.Statements;
using Npgsql;
using NpgsqlTypes;
using Xunit;

namespace InnoAndLogic.Scoring.Data.Tests.Statements;

public class GetFxRatesStmtTests {
    private static readonly DateOnly Target = new(2026, 10, 31);

    [Fact]
    public void Sql_ReadsTheLatestRowPerPairAndSourceWithinTheWindow() {
        string sql = GetFxRatesStmt.Sql;

        Assert.Contains("SELECT DISTINCT ON (base_currency, quote_currency, source)", sql);
        Assert.Contains("FROM scoring_shared.fx_rates", sql);
        Assert.Contains("rate_date BETWEEN @from_date AND @target_date", sql);
        Assert.Contains("(base_currency = ANY(@currencies) AND quote_currency = 'CAD')", sql);
        Assert.Contains("(base_currency = 'CAD' AND quote_currency = ANY(@currencies))", sql);
        Assert.Contains("ORDER BY base_currency, quote_currency, source, rate_date DESC", sql);
    }

    [Fact]
    public void Constructor_BindsTheWindowAndTheNonCadCurrencies() {
        GetFxRatesStmt stmt = new(new List<string> { "USD", "CAD", "EUR", "USD" }, Target, maxLagDays: 7, transaction: null);

        IReadOnlyCollection<NpgsqlParameter> parameters = stmt.BoundParameters();

        Assert.Equal(new DateOnly(2026, 10, 24), stmt.FromDate);
        Assert.Equal(Target, stmt.TargetDate);
        Assert.Equal(new[] { "USD", "EUR" }, stmt.Currencies);
        Assert.Equal(3, parameters.Count);
        foreach (NpgsqlParameter parameter in parameters) {
            if (parameter.ParameterName == "currencies")
                Assert.Equal(NpgsqlDbType.Array | NpgsqlDbType.Text, parameter.NpgsqlDbType);
            else
                Assert.Equal(NpgsqlDbType.Date, parameter.NpgsqlDbType);
        }
    }

    [Fact]
    public void Constructor_WithANegativeLag_Throws() {
        Assert.Throws<ArgumentOutOfRangeException>(() => new GetFxRatesStmt(new List<string> { "USD" }, Target, maxLagDays: -1, transaction: null));
    }
}
