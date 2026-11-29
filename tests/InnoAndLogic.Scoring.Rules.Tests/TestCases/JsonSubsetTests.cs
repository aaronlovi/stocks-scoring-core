using System.Collections.Generic;
using System.Text.Json.Nodes;
using InnoAndLogic.Scoring.TestCases;
using Xunit;

namespace InnoAndLogic.Scoring.Rules.Tests.TestCases;

public class JsonSubsetTests {
    private static List<string> Compare(string expected, string actual) {
        List<string> mismatches = new();
        JsonSubset.Compare("x", JsonNode.Parse(expected), JsonNode.Parse(actual), mismatches);
        return mismatches;
    }

    [Fact]
    public void Compare_IgnoresFieldsTheExpectationLeavesOut() {
        Assert.Empty(Compare("""{"a": 1}""", """{"a": 1, "b": 2}"""));
    }

    [Fact]
    public void Compare_ComparesNestedObjects() {
        Assert.Empty(Compare("""{"a": {"b": true}}""", """{"a": {"b": true, "c": 3}}"""));
        Assert.Equal(new List<string> { "x.a.b: expected true, got false" }, Compare("""{"a": {"b": true}}""", """{"a": {"b": false}}"""));
    }

    [Fact]
    public void Compare_ComparesDecimalsByValue() {
        Assert.Empty(Compare("""{"a": 12.340}""", """{"a": 12.34}"""));
        Assert.Single(Compare("""{"a": 12.34}""", """{"a": 12.3400000001}"""));
    }

    [Fact]
    public void Compare_ToleratesGrowthWithinOneInATrillion() {
        Assert.Empty(Compare("""{"growth": 0.07}""", """{"growth": 0.0700000000001}"""));
        Assert.Single(Compare("""{"growth": 0.07}""", """{"growth": 0.070000000002}"""));
    }

    [Fact]
    public void Compare_DistinguishesNullFromAValue() {
        Assert.Empty(Compare("""{"a": null}""", """{"a": null}"""));
        Assert.Single(Compare("""{"a": null}""", """{"a": 0}"""));
        Assert.Single(Compare("""{"a": 0}""", """{"a": null}"""));
    }

    [Fact]
    public void Compare_ReportsAMissingField() {
        Assert.Equal(new List<string> { "x.b: missing" }, Compare("""{"b": 1}""", """{"a": 1}"""));
    }

    [Fact]
    public void Compare_ComparesArraysElementByElement() {
        Assert.Empty(Compare("""[1, {"a": 2}]""", """[1, {"a": 2, "b": 3}]"""));
        Assert.Single(Compare("""[1, 2]""", """[1, 2, 3]"""));
        Assert.Single(Compare("""[1, 2]""", """[1, 3]"""));
    }

    [Fact]
    public void Compare_ComparesStringsAndBooleansExactly() {
        Assert.Empty(Compare("""{"s": "Bank", "b": false}""", """{"s": "Bank", "b": false}"""));
        Assert.Single(Compare("""{"s": "bank"}""", """{"s": "Bank"}"""));
        Assert.Single(Compare("""{"s": "1"}""", """{"s": 1}"""));
    }
}
