using System;
using System.Collections.Generic;
using System.Data.Common;
using InnoAndLogic.Persistence.Statements.Postgres;
using InnoAndLogic.Scoring.Data.Fx;
using Npgsql;
using NpgsqlTypes;

namespace InnoAndLogic.Scoring.Data.Statements;

/// <summary>
/// One read per scoring date (LLD 10.2): for the currencies against CAD in either direction, the latest row per
/// (base, quote, source) dated within <c>target − lag … target</c>.
/// </summary>
internal sealed class GetFxRatesStmt : PostgresQueryDbStmtBase {
    internal const string Sql =
        "SELECT DISTINCT ON (base_currency, quote_currency, source) rate_date, base_currency, quote_currency, rate, source\n" +
        "FROM " + SharedSchemaMigrations.SchemaName + ".fx_rates\n" +
        "WHERE rate_date BETWEEN @from_date AND @target_date\n" +
        "  AND ((base_currency = ANY(@currencies) AND quote_currency = '" + FxSources.PivotCurrency + "')\n" +
        "    OR (base_currency = '" + FxSources.PivotCurrency + "' AND quote_currency = ANY(@currencies)))\n" +
        "ORDER BY base_currency, quote_currency, source, rate_date DESC";

    private readonly NpgsqlTransaction? _transaction;
    private readonly List<FxRateRow> _rows = new();

    /// <param name="currencies">Validated currency codes; CAD and duplicates are dropped (CAD needs no rate).</param>
    /// <param name="target">The month-end target.</param>
    /// <param name="maxLagDays">How many days before the target a rate may be dated.</param>
    /// <param name="transaction">The connection's open transaction, if any, so the read sees its snapshot.</param>
    internal GetFxRatesStmt(IReadOnlyList<string> currencies, DateOnly target, int maxLagDays, NpgsqlTransaction? transaction)
        : base(Sql, nameof(GetFxRatesStmt)) {
        if (maxLagDays < 0)
            throw new ArgumentOutOfRangeException(nameof(maxLagDays), maxLagDays, "The lag can't be negative.");
        List<string> distinct = new();
        foreach (string currency in currencies) {
            if (currency != FxSources.PivotCurrency && !distinct.Contains(currency))
                distinct.Add(currency);
        }
        Currencies = distinct.ToArray();
        TargetDate = target;
        FromDate = target.AddDays(-maxLagDays);
        _transaction = transaction;
    }

    /// <summary>The non-CAD currencies queried, in the order given.</summary>
    internal string[] Currencies { get; }

    /// <summary>The oldest rate date read.</summary>
    internal DateOnly FromDate { get; }

    /// <summary>The newest rate date read: the month-end target.</summary>
    internal DateOnly TargetDate { get; }

    /// <summary>The rows read by the last execution.</summary>
    internal IReadOnlyList<FxRateRow> Rows => _rows;

    /// <summary>The bound parameters, for tests.</summary>
    internal IReadOnlyCollection<NpgsqlParameter> BoundParameters() => GetBoundParameters();

    protected override IReadOnlyCollection<NpgsqlParameter> GetBoundParameters() => new List<NpgsqlParameter> {
        new("from_date", NpgsqlDbType.Date) { Value = FromDate },
        new("target_date", NpgsqlDbType.Date) { Value = TargetDate },
        new("currencies", NpgsqlDbType.Array | NpgsqlDbType.Text) { Value = Currencies },
    };

    protected override NpgsqlCommand CreateCommand(string sql, NpgsqlConnection conn) =>
        new(sql, conn, _transaction);

    protected override void ClearResults() => _rows.Clear();

    protected override bool ProcessCurrentRow(DbDataReader reader) {
        _rows.Add(new FxRateRow(
            RateDate: reader.GetFieldValue<DateOnly>(0),
            BaseCurrency: reader.GetString(1).Trim(),
            QuoteCurrency: reader.GetString(2).Trim(),
            Rate: reader.GetDecimal(3),
            Source: reader.GetString(4)));
        return true;
    }
}
