using System.Collections.Generic;
using InnoAndLogic.Scoring.Rules.Aggregation;
using InnoAndLogic.Scoring.Rules.Common;
using InnoAndLogic.Scoring.Rules.Evaluation;
using InnoAndLogic.Scoring.Rules.Input;
using InnoAndLogic.Scoring.Rules.Options;
using Xunit;
using static InnoAndLogic.Scoring.Rules.Tests.Support.TestInputs;

namespace InnoAndLogic.Scoring.Rules.Tests.Evaluation;

public class CheckCatalogTests {
    private static readonly string[] SixYears = { "2025-12-31", "2024-12-31", "2023-12-31", "2022-12-31", "2021-12-31", "2020-12-31" };

    private static IReadOnlyList<CheckResult> Evaluated(CompanyInput input, EvaluationRules rules) {
        CompanyFigures figures = Aggregator.Aggregate(input, new AggregationRules()).Value!;
        return Evaluator.Evaluate(figures, Market(), rules).Value!.Checks;
    }

    private static CompanyInput InputFor(Scorecard scorecard) => scorecard switch {
        Scorecard.Ordinary => Company(SixYears),
        Scorecard.Bank => Bank(SixYears),
        Scorecard.Lender => Bank(SixYears) with { Group = FinancialGroup.Lender },
        Scorecard.Insurer => Bank(SixYears) with { Group = FinancialGroup.Insurer },
        _ => Bank(SixYears) with { Group = FinancialGroup.Investment },
    };

    public static TheoryData<Scorecard> Scorecards() => new() {
        Scorecard.Ordinary, Scorecard.Bank, Scorecard.Lender, Scorecard.Insurer, Scorecard.Investment,
    };

    [Theory]
    [MemberData(nameof(Scorecards))]
    public void For_ListsSixteenChecksNumberedInOrder(Scorecard scorecard) {
        IReadOnlyList<CheckDefinition> checks = CheckCatalog.For(scorecard, new EvaluationRules());

        Assert.Equal(16, checks.Count);
        for (int i = 0; i < checks.Count; i++)
            Assert.Equal(i + 1, checks[i].Number);
    }

    [Theory]
    [MemberData(nameof(Scorecards))]
    public void For_NamesEachCheckAsTheEvaluationDoes(Scorecard scorecard) {
        IReadOnlyList<CheckDefinition> catalog = CheckCatalog.For(scorecard, new EvaluationRules());
        IReadOnlyList<CheckResult> evaluated = Evaluated(InputFor(scorecard), new EvaluationRules());

        for (int i = 0; i < 16; i++)
            Assert.Equal(evaluated[i].Name, catalog[i].Name);
    }

    [Theory]
    [MemberData(nameof(Scorecards))]
    public void For_GivesTheThresholdsAUsdPricedFullWindowCompanyGets(Scorecard scorecard) {
        IReadOnlyList<CheckDefinition> catalog = CheckCatalog.For(scorecard, new EvaluationRules());
        IReadOnlyList<CheckResult> evaluated = Evaluated(InputFor(scorecard), new EvaluationRules());

        for (int i = 0; i < 16; i++) {
            bool financialPrice = scorecard != Scorecard.Ordinary && i == 2; // F-3 shows the company's own multiple
            if (!financialPrice)
                Assert.Equal(evaluated[i].Threshold, catalog[i].Threshold);
        }
    }

    [Fact]
    public void For_TheFinancialPriceCheck_DescribesTheMultipleInWords() {
        Assert.Equal("≤ the book multiple", CheckCatalog.For(Scorecard.Bank, new EvaluationRules())[2].Threshold);
    }

    [Fact]
    public void For_FollowsTheRules() {
        EvaluationRules rules = new() {
            BookValueFloorUsd = 200_000_000m,
            MaxPriceTargetReturnPct = 9m,
            RoeConsistencyWindowYears = 6,
            RoeConsistencyMinYears = 5,
            RoeConsistencyMinUsableYears = 3,
            FinancialLowerEarningsYieldPct = 7m,
        };

        IReadOnlyList<CheckDefinition> ordinary = CheckCatalog.For(Scorecard.Ordinary, rules);
        IReadOnlyList<CheckDefinition> bank = CheckCatalog.For(Scorecard.Bank, rules);

        Assert.Equal("> 200000000 USD", ordinary[1].Threshold);
        Assert.Equal("≥ 9", ordinary[5].Threshold);
        Assert.Equal("≥ 9", ordinary[6].Threshold);
        Assert.Equal("≥ 5 of 6 years ≥ 10%", ordinary[15].Threshold);
        Assert.Equal("> 200000000 USD", bank[1].Threshold);
        Assert.Equal("≥ 7", bank[6].Threshold);
    }

    [Fact]
    public void For_TheCapitalCheck_DependsOnTheGroup() {
        EvaluationRules rules = new();

        Assert.Equal("≥ 5", CheckCatalog.For(Scorecard.Bank, rules)[0].Threshold);
        Assert.Equal("≥ 10", CheckCatalog.For(Scorecard.Lender, rules)[0].Threshold);
        Assert.Equal("≥ 5", CheckCatalog.For(Scorecard.Insurer, rules)[0].Threshold);
        Assert.Equal("≥ 30", CheckCatalog.For(Scorecard.Investment, rules)[0].Threshold);
    }

    [Fact]
    public void For_WithNullRules_Throws() {
        Assert.Throws<System.ArgumentNullException>(() => CheckCatalog.For(Scorecard.Ordinary, null!));
    }
}
