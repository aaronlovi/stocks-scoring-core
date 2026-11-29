using InnoAndLogic.Scoring.Rules.Evaluation;
using InnoAndLogic.Scoring.Rules.Options;
using Xunit;

namespace InnoAndLogic.Scoring.Rules.Tests.Evaluation;

public class RoeConsistencyTests {
    [Theory]
    [InlineData(8, 5, 4, true)]
    [InlineData(5, 5, 4, true)]
    [InlineData(4, 4, 3, true)]
    [InlineData(3, 3, 2, true)]
    [InlineData(2, 2, 1, false)]
    [InlineData(0, 0, 1, false)]
    public void Window_WithTheDefaultRules_MatchesCheckSixteen(int roeYears, int considered, int required, bool available) {
        Assert.Equal(new RoeConsistencyWindow(considered, required, available), RoeConsistency.Window(roeYears, new EvaluationRules()));
    }

    [Fact]
    public void Window_FollowsTheRules() {
        EvaluationRules rules = new() { RoeConsistencyWindowYears = 7, RoeConsistencyMinYears = 5, RoeConsistencyMinUsableYears = 4 };

        Assert.Equal(new RoeConsistencyWindow(7, 5, true), RoeConsistency.Window(9, rules));
        Assert.Equal(new RoeConsistencyWindow(3, 1, false), RoeConsistency.Window(3, rules));
    }

    [Fact]
    public void Window_WithNegativeYears_Throws() {
        Assert.Throws<System.ArgumentOutOfRangeException>(() => RoeConsistency.Window(-1, new EvaluationRules()));
    }
}
