using System.Collections.Generic;
using System.Text.Json.Nodes;
using InnoAndLogic.Scoring.Rules.Options;
using InnoAndLogic.Scoring.TestCases;
using Xunit;
using static InnoAndLogic.Scoring.Rules.Tests.Support.TestInputs;

namespace InnoAndLogic.Scoring.Rules.Tests.TestCases;

public class TestCaseRunnerTests {
    private static ScoringTestCase Case(string? figures, string? result) => new(
        Id: "T-runner",
        Description: "runner test",
        Rules: new TestCaseRules(),
        Input: Company("2025-12-31", "2024-12-31", "2023-12-31", "2022-12-31", "2021-12-31"),
        Market: Market(price: 10m, shares: 100),
        Expect: new TestCaseExpectations(
            figures is null ? null : JsonNode.Parse(figures)!.AsObject(),
            result is null ? null : JsonNode.Parse(result)!.AsObject()));

    [Fact]
    public void Run_WithMatchingExpectations_Passes() {
        TestCaseOutcome outcome = TestCaseRunner.Run(Case(
            """{"historyYears": 5, "roeOwnerEarnings": {"signFail": false}}""",
            """{"scorecard": "Ordinary", "checks": "PFPPPFPPPPPPPFPP", "score": 13, "maxPrice": 3.75, "isStale": false}"""));

        Assert.True(outcome.Passed, string.Join("; ", outcome.Mismatches));
        Assert.Equal("T-runner", outcome.Id);
    }

    [Fact]
    public void Run_ReportsEachMismatch() {
        TestCaseOutcome outcome = TestCaseRunner.Run(Case(
            """{"historyYears": 4}""",
            """{"checks": "PPPPPPPPPPPPPPPP", "score": 16}"""));

        Assert.False(outcome.Passed);
        Assert.Equal(3, outcome.Mismatches.Count);
        Assert.Contains("figures.historyYears: expected 4, got 5", outcome.Mismatches);
        Assert.Contains("result.score: expected 16, got 13", outcome.Mismatches);
    }

    [Fact]
    public void Run_WithNoExpectations_Passes() {
        Assert.True(TestCaseRunner.Run(Case(null, null)).Passed);
    }

    [Fact]
    public void Run_WithInputThatFailsStageOne_ReportsTheError() {
        ScoringTestCase badCase = Case(null, null) with { Input = Company("2025-12-31") with { ReportingCurrency = "usd" } };

        TestCaseOutcome outcome = TestCaseRunner.Run(badCase);

        Assert.False(outcome.Passed);
        Assert.StartsWith("aggregate: InvalidInput", outcome.Mismatches[0]);
    }

    [Fact]
    public void Run_UsesTheCaseRules() {
        ScoringTestCase windowOfThree = Case("""{"historyYears": 3}""", null) with {
            Rules = new TestCaseRules { Aggregation = new AggregationRules { WindowYears = 3 } },
        };

        Assert.True(TestCaseRunner.Run(windowOfThree).Passed);
    }
}
