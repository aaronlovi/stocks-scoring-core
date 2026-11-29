using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace InnoAndLogic.Scoring.TestCases;

/// <summary>Loads the shared test cases embedded in this package (LLD 11.2).</summary>
public static class TestCaseLoader {
    private const string ResourcePrefix = "Cases.";
    private const string ResourceSuffix = ".json";

    /// <summary>camelCase; an unknown field is an error, so a mistyped field can't silently read as missing.</summary>
    internal static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web) {
        UnmappedMemberHandling = JsonUnmappedMemberHandling.Disallow,
    };

    private static readonly Lazy<IReadOnlyList<ScoringTestCase>> Cases = new(Load);

    /// <summary>Every embedded case, sorted by id. A malformed case or a duplicate id throws: the package itself is broken.</summary>
    public static IReadOnlyList<ScoringTestCase> LoadAll() => Cases.Value;

    /// <summary>The case with <paramref name="id"/>; throws when there is none.</summary>
    public static ScoringTestCase Find(string id) {
        foreach (ScoringTestCase testCase in LoadAll()) {
            if (testCase.Id == id)
                return testCase;
        }
        throw new KeyNotFoundException($"No shared test case '{id}'.");
    }

    private static IReadOnlyList<ScoringTestCase> Load() {
        Assembly assembly = typeof(TestCaseLoader).Assembly;
        List<ScoringTestCase> cases = new();
        HashSet<string> ids = new(StringComparer.Ordinal);
        foreach (string resourceName in assembly.GetManifestResourceNames()) {
            if (!resourceName.StartsWith(ResourcePrefix, StringComparison.Ordinal) || !resourceName.EndsWith(ResourceSuffix, StringComparison.Ordinal))
                continue;
            using Stream stream = assembly.GetManifestResourceStream(resourceName)
                ?? throw new InvalidDataException($"{resourceName}: the resource can't be read.");
            using StreamReader reader = new(stream);
            ScoringTestCase testCase = Parse(resourceName, reader.ReadToEnd());
            if (!ids.Add(testCase.Id))
                throw new InvalidDataException($"{resourceName}: the id '{testCase.Id}' is used twice.");
            cases.Add(testCase);
        }
        cases.Sort((first, second) => string.CompareOrdinal(first.Id, second.Id));
        return cases;
    }

    /// <summary>One case from its JSON; throws <see cref="InvalidDataException"/> naming <paramref name="name"/> when it is malformed.</summary>
    internal static ScoringTestCase Parse(string name, string json) {
        ScoringTestCase? testCase;
        try {
            testCase = JsonSerializer.Deserialize<ScoringTestCase>(json, JsonOptions);
        } catch (JsonException error) {
            throw new InvalidDataException($"{name}: {error.Message}", error);
        }
        if (testCase is null || string.IsNullOrEmpty(testCase.Id))
            throw new InvalidDataException($"{name}: a case needs an id.");
        if (testCase.Input is null || testCase.Market is null)
            throw new InvalidDataException($"{name}: a case needs an input and a market.");
        return testCase with {
            Description = testCase.Description ?? "",
            Rules = testCase.Rules ?? new TestCaseRules(),
            Expect = testCase.Expect ?? new TestCaseExpectations(null, null),
        };
    }
}
