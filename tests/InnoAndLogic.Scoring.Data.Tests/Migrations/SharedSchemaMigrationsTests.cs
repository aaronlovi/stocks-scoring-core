using System;
using System.IO;
using System.Linq;
using System.Reflection;
using InnoAndLogic.Persistence;
using InnoAndLogic.Scoring.Data;
using Microsoft.Extensions.Logging.Abstractions;
using Xunit;

namespace InnoAndLogic.Scoring.Data.Tests.Migrations;

public class SharedSchemaMigrationsTests {
    private const string ScriptSuffix = "Migrations.V001__CreateFxRates.sql";

    private static string ScriptText() {
        Assembly assembly = typeof(SharedSchemaMigrations).Assembly;
        string name = assembly.GetManifestResourceNames().Single(resource => resource.EndsWith(ScriptSuffix, StringComparison.Ordinal));
        using Stream stream = assembly.GetManifestResourceStream(name)!;
        using StreamReader reader = new(stream);
        return reader.ReadToEnd();
    }

    [Fact]
    public void Script_IsEmbeddedUnderAnEvolveVersionName() {
        string[] scripts = typeof(SharedSchemaMigrations).Assembly.GetManifestResourceNames()
            .Where(resource => resource.EndsWith(".sql", StringComparison.Ordinal)).ToArray();

        Assert.Single(scripts);
        Assert.Equal("InnoAndLogic.Scoring.Data." + ScriptSuffix, scripts[0]);
    }

    [Fact]
    public void Script_CreatesFxRatesInThePlaceholderSchema() {
        string script = ScriptText();

        Assert.Contains("CREATE TABLE IF NOT EXISTS ${schema}.fx_rates (", script);
        Assert.Contains("CREATE INDEX IF NOT EXISTS idx_fx_rates_pair_date ON ${schema}.fx_rates (base_currency, quote_currency, rate_date DESC);", script);
        Assert.DoesNotContain("scoring_shared", script);
    }

    [Theory]
    [InlineData("rate_date       date           NOT NULL")]
    [InlineData("base_currency   char(3)        NOT NULL CHECK (base_currency ~ '^[A-Z]{3}$')")]
    [InlineData("quote_currency  char(3)        NOT NULL CHECK (quote_currency ~ '^[A-Z]{3}$')")]
    [InlineData("rate            numeric(20,10) NOT NULL CHECK (rate > 0)")]
    [InlineData("source          varchar(32)    NOT NULL")]
    [InlineData("fetched_at      timestamptz    NOT NULL DEFAULT now()")]
    [InlineData("PRIMARY KEY (rate_date, base_currency, quote_currency, source)")]
    public void Script_DefinesEachColumnAndTheKeyAsDesigned(string definition) {
        Assert.Contains(definition, ScriptText());
    }

    [Theory]
    [InlineData("COMMENT ON TABLE ${schema}.fx_rates IS")]
    [InlineData("COMMENT ON COLUMN ${schema}.fx_rates.rate_date IS")]
    [InlineData("COMMENT ON COLUMN ${schema}.fx_rates.base_currency IS")]
    [InlineData("COMMENT ON COLUMN ${schema}.fx_rates.quote_currency IS")]
    [InlineData("COMMENT ON COLUMN ${schema}.fx_rates.rate IS")]
    [InlineData("COMMENT ON COLUMN ${schema}.fx_rates.source IS")]
    [InlineData("COMMENT ON COLUMN ${schema}.fx_rates.fetched_at IS")]
    public void Script_CommentsTheTableAndEveryColumn(string comment) {
        Assert.Contains(comment, ScriptText());
    }

    [Fact]
    public void CreateOptions_UseTheSharedSchemaAndItsPlaceholder() {
        DatabaseOptions options = SharedSchemaMigrations.CreateOptions("Host=localhost;Database=x");

        Assert.Equal("Host=localhost;Database=x", options.ConnectionString);
        Assert.Equal("scoring_shared", options.DatabaseSchema);
        Assert.Equal("scoring_shared", options.Placeholders["${schema}"]);
        Assert.Equal("scoring_shared", SharedSchemaMigrations.SchemaName);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public void Up_WithoutAConnectionString_Throws(string connectionString) {
        Assert.Throws<ArgumentException>(() => SharedSchemaMigrations.Up(NullLoggerFactory.Instance, connectionString));
    }

    [Fact]
    public void Up_WithNullArguments_Throws() {
        Assert.Throws<ArgumentNullException>(() => SharedSchemaMigrations.Up(null!, "Host=localhost"));
        Assert.Throws<ArgumentNullException>(() => SharedSchemaMigrations.Up(NullLoggerFactory.Instance, null!));
    }
}
