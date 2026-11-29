using System.Collections.Generic;
using System.Text.Json;
using System.Text.Json.Nodes;

namespace InnoAndLogic.Scoring.TestCases;

/// <summary>
/// Compares an expected JSON fragment with actual JSON: every expected field must be present and equal; fields the
/// expectation leaves out are ignored. Numbers compare as decimals, exactly, except <c>growth</c> (F-13) to 1e-12.
/// </summary>
internal static class JsonSubset {
    internal const decimal GrowthTolerance = 1e-12m;
    private const string GrowthField = "growth";

    internal static void Compare(string path, JsonNode? expected, JsonNode? actual, List<string> mismatches) {
        if (expected is null || actual is null) {
            if (expected is not null || actual is not null)
                mismatches.Add($"{path}: expected {Show(expected)}, got {Show(actual)}");
            return;
        }

        switch (expected) {
            case JsonObject expectedObject:
                if (actual is not JsonObject actualObject) {
                    mismatches.Add($"{path}: expected an object, got {Show(actual)}");
                    return;
                }
                foreach ((string fieldName, JsonNode? expectedValue) in expectedObject) {
                    string fieldPath = $"{path}.{fieldName}";
                    if (!actualObject.TryGetPropertyValue(fieldName, out JsonNode? actualValue))
                        mismatches.Add($"{fieldPath}: missing");
                    else
                        Compare(fieldPath, expectedValue, actualValue, mismatches);
                }
                return;

            case JsonArray expectedArray:
                if (actual is not JsonArray actualArray || actualArray.Count != expectedArray.Count) {
                    mismatches.Add($"{path}: expected {Show(expected)}, got {Show(actual)}");
                    return;
                }
                for (int i = 0; i < expectedArray.Count; i++)
                    Compare($"{path}[{i}]", expectedArray[i], actualArray[i], mismatches);
                return;

            default:
                if (!ValuesMatch(path, expected, actual))
                    mismatches.Add($"{path}: expected {Show(expected)}, got {Show(actual)}");
                return;
        }
    }

    private static bool ValuesMatch(string path, JsonNode expected, JsonNode actual) {
        JsonValueKind expectedKind = expected.GetValueKind();
        if (expectedKind != actual.GetValueKind())
            return false;
        if (expectedKind != JsonValueKind.Number)
            return expected.ToJsonString() == actual.ToJsonString();

        decimal expectedNumber = expected.GetValue<decimal>();
        decimal actualNumber = actual.GetValue<decimal>();
        if (path.EndsWith("." + GrowthField))
            return decimal.Abs(expectedNumber - actualNumber) <= GrowthTolerance;
        return expectedNumber == actualNumber;
    }

    private static string Show(JsonNode? node) => node is null ? "null" : node.ToJsonString();
}
