using System.Collections.Generic;
using System.Text.Json;
using System.Text.Json.Nodes;
using InnoAndLogic.Scoring.Rules.Aggregation;
using InnoAndLogic.Scoring.Rules.Common;
using InnoAndLogic.Scoring.Rules.Evaluation;

namespace InnoAndLogic.Scoring.TestCases;

/// <summary>
/// Runs a shared case through Aggregate and Evaluate and compares the expected fields. The consumers' smoke tests and
/// the core's own suite use this one comparison.
/// </summary>
public static class TestCaseRunner {
    /// <summary>Runs <paramref name="testCase"/> through both stages and lists every expected field that didn't match.</summary>
    public static TestCaseOutcome Run(ScoringTestCase testCase) {
        List<string> mismatches = new();

        Result<CompanyFigures> figures = Aggregator.Aggregate(testCase.Input, testCase.Rules.Aggregation);
        if (figures.IsFailure)
            return Failed(testCase, $"aggregate: {figures.ErrorCode} {figures.ErrorMessage}");
        Result<ScoreResult> score = Evaluator.Evaluate(figures.Value!, testCase.Market, testCase.Rules.Evaluation);
        if (score.IsFailure)
            return Failed(testCase, $"evaluate: {score.ErrorCode} {score.ErrorMessage}");

        if (testCase.Expect.Figures is JsonObject expectedFigures)
            JsonSubset.Compare("figures", expectedFigures, ToJson(figures.Value!), mismatches);
        if (testCase.Expect.Result is JsonObject expectedResult) {
            JsonObject actualResult = ToJson(score.Value!);
            actualResult["checks"] = ScoreEncoding.Encode(score.Value!).Substring(1);
            JsonSubset.Compare("result", expectedResult, actualResult, mismatches);
        }
        return new TestCaseOutcome(testCase.Id, mismatches.Count == 0, mismatches);
    }

    private static JsonObject ToJson<T>(T value) =>
        JsonNode.Parse(JsonSerializer.Serialize(value, TestCaseLoader.JsonOptions))!.AsObject();

    private static TestCaseOutcome Failed(ScoringTestCase testCase, string mismatch) =>
        new(testCase.Id, false, new List<string> { mismatch });
}
