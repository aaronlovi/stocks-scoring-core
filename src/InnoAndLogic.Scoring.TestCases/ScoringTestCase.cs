using System.Collections.Generic;
using System.Text.Json.Nodes;
using InnoAndLogic.Scoring.Rules.Input;
using InnoAndLogic.Scoring.Rules.Options;

namespace InnoAndLogic.Scoring.TestCases;

/// <summary>One shared test case (LLD 11.2): synthetic inputs and the figures and result they must give.</summary>
/// <param name="Id">The case's id, such as "C014-roe-negative-equity-year-fails"; unique and sorted.</param>
/// <param name="Description">What the case shows, with the rule it covers.</param>
/// <param name="Rules">The options for both stages; the defaults unless the case changes them.</param>
/// <param name="Input">The company's stage-1 input.</param>
/// <param name="Market">The stage-2 market input.</param>
/// <param name="Expect">The fields the case is about; every other field is not compared.</param>
public sealed record ScoringTestCase(
    string Id,
    string Description,
    TestCaseRules Rules,
    CompanyInput Input,
    MarketInput Market,
    TestCaseExpectations Expect);

/// <summary>A case's options for both stages.</summary>
public sealed record TestCaseRules {
    /// <summary>Stage 1's options; the defaults when the case gives none.</summary>
    public AggregationRules Aggregation { get; init; } = new();

    /// <summary>Stage 2's options; the defaults when the case gives none.</summary>
    public EvaluationRules Evaluation { get; init; } = new();
}

/// <summary>A case's expected values, as partial camelCase JSON.</summary>
/// <param name="Figures">Fields of <c>CompanyFigures</c> to compare; null = none.</param>
/// <param name="Result">Fields of <c>ScoreResult</c> to compare, with <c>checks</c> as the 16 letters P, F, N in order; null = none.</param>
public sealed record TestCaseExpectations(JsonObject? Figures, JsonObject? Result);

/// <summary>The outcome of running one case.</summary>
/// <param name="Id">The case's id.</param>
/// <param name="Passed">True when every expected field matched.</param>
/// <param name="Mismatches">One line per field that didn't match, with its path, or the stage that failed.</param>
public sealed record TestCaseOutcome(string Id, bool Passed, IReadOnlyList<string> Mismatches);
