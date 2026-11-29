using System.Collections.Generic;
using InnoAndLogic.Scoring.TestCases;
using Xunit;

namespace InnoAndLogic.Scoring.Rules.Tests.TestCases;

public class TestCaseLoaderTests {
    [Fact]
    public void LoadAll_ReadsTheEmbeddedCasesSortedById() {
        IReadOnlyList<ScoringTestCase> cases = TestCaseLoader.LoadAll();

        Assert.NotEmpty(cases);
        for (int i = 1; i < cases.Count; i++)
            Assert.True(string.CompareOrdinal(cases[i - 1].Id, cases[i].Id) < 0);
    }

    [Fact]
    public void LoadAll_TypesTheInputs() {
        ScoringTestCase first = TestCaseLoader.LoadAll()[0];

        Assert.False(string.IsNullOrEmpty(first.Description));
        Assert.NotEmpty(first.Input.Years);
        Assert.NotNull(first.Market);
        Assert.NotNull(first.Rules.Aggregation);
        Assert.NotNull(first.Rules.Evaluation);
    }

    [Fact]
    public void Parse_WithMalformedJson_ThrowsNamingTheCase() {
        System.IO.InvalidDataException error = Assert.Throws<System.IO.InvalidDataException>(() => TestCaseLoader.Parse("Cases.bad.json", "{ not json"));

        Assert.Contains("Cases.bad.json", error.Message);
    }

    [Fact]
    public void Parse_WithAMistypedField_ThrowsNamingTheCase() {
        string json = """{"id": "x", "input": {}, "market": {}, "expcet": {}}""";

        System.IO.InvalidDataException error = Assert.Throws<System.IO.InvalidDataException>(() => TestCaseLoader.Parse("Cases.typo.json", json));

        Assert.Contains("Cases.typo.json", error.Message);
        Assert.Contains("expcet", error.Message);
    }

    [Fact]
    public void Parse_WithoutAnInputOrMarket_Throws() {
        Assert.Throws<System.IO.InvalidDataException>(() => TestCaseLoader.Parse("Cases.noinput.json", """{"id": "x", "description": "x"}"""));
    }

    [Fact]
    public void Parse_WithoutAnId_Throws() {
        Assert.Throws<System.IO.InvalidDataException>(() => TestCaseLoader.Parse("Cases.noid.json", """{"description": "x"}"""));
    }
}

/// <summary>Every shared case (LLD 11.3) through both stages.</summary>
public class SharedCasesTests {
    public static IEnumerable<object[]> CaseIds() {
        foreach (ScoringTestCase testCase in TestCaseLoader.LoadAll())
            yield return new object[] { testCase.Id };
    }

    [Fact]
    public void SharedCases_CoverTheOrdinaryList() {
        HashSet<string> prefixes = new();
        foreach (ScoringTestCase testCase in TestCaseLoader.LoadAll())
            prefixes.Add(testCase.Id.Split('-')[0]);

        List<string> missing = new();
        for (int check = 1; check <= 16; check++) {
            foreach (char outcome in "abc") {
                if (check == 12 && outcome == 'c')
                    continue;   // check 12 is never N/A
                string prefix = $"C{check:000}{outcome}";
                if (!prefixes.Contains(prefix))
                    missing.Add(prefix);
            }
        }
        for (int number = 17; number <= 22; number++) {
            if (!prefixes.Contains($"C{number:000}"))
                missing.Add($"C{number:000}");
        }

        Assert.Empty(missing);
    }

    [Theory]
    [MemberData(nameof(CaseIds))]
    public void SharedCase_MatchesItsExpectations(string id) {
        ScoringTestCase testCase = TestCaseLoader.Find(id);

        TestCaseOutcome outcome = TestCaseRunner.Run(testCase);

        Assert.True(outcome.Passed, $"{id}: {string.Join("; ", outcome.Mismatches)}");
    }
}
