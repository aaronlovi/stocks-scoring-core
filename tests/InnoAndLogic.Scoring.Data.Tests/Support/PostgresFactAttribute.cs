using System;
using Xunit;

namespace InnoAndLogic.Scoring.Data.Tests.Support;

/// <summary>
/// A test that needs a real Postgres: it runs only when <c>SCORING_TEST_POSTGRES</c> holds a connection string to a
/// scratch database, and is skipped otherwise (CI and normal runs need no database, LLD 11.1).
/// </summary>
public sealed class PostgresFactAttribute : FactAttribute {
    public const string ConnectionStringVariable = "SCORING_TEST_POSTGRES";

    public PostgresFactAttribute() {
        if (string.IsNullOrWhiteSpace(ConnectionString))
            Skip = $"Set {ConnectionStringVariable} to a scratch database's connection string to run it.";
    }

    public static string? ConnectionString => Environment.GetEnvironmentVariable(ConnectionStringVariable);
}
