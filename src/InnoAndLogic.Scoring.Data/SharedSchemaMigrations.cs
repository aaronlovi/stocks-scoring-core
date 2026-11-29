using System;
using System.Collections.Generic;
using System.Reflection;
using InnoAndLogic.Persistence;
using InnoAndLogic.Persistence.Migrations;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace InnoAndLogic.Scoring.Data;

/// <summary>
/// Creates and upgrades the schema both consumers share (LLD 10.1): <c>scoring_shared</c>, with its own Evolve
/// changelog, from this assembly's embedded scripts. Each consumer calls <see cref="Up"/> at start-up, after its own
/// migrations; tsx-ops never calls it.
/// </summary>
public static class SharedSchemaMigrations {
    /// <summary>The shared schema's name.</summary>
    public const string SchemaName = "scoring_shared";

    /// <summary>The placeholder the scripts use for the schema, in Evolve's <c>${name}</c> form.</summary>
    public const string SchemaPlaceholder = "${schema}";

    /// <summary>
    /// Applies every pending shared migration. Throws when a migration fails: the consumer stops at start-up, as it does
    /// for its own migrations.
    /// </summary>
    public static void Up(ILoggerFactory loggerFactory, string connectionString) {
        ArgumentNullException.ThrowIfNull(loggerFactory);
        ArgumentNullException.ThrowIfNull(connectionString);
        if (string.IsNullOrWhiteSpace(connectionString))
            throw new ArgumentException("A connection string is needed for the shared schema.", nameof(connectionString));

        List<Assembly> scriptAssemblies = new() { typeof(SharedSchemaMigrations).Assembly };
        DbMigrations migrations = new(loggerFactory, Options.Create(CreateOptions(connectionString)), scriptAssemblies);
        migrations.Up();
    }

    /// <summary>The options for InnoAndLogic's migrator: the shared schema, and the placeholder passed explicitly.</summary>
    internal static DatabaseOptions CreateOptions(string connectionString) => new() {
        ConnectionString = connectionString,
        DatabaseSchema = SchemaName,
        Placeholders = new Dictionary<string, string> { [SchemaPlaceholder] = SchemaName },
    };
}
