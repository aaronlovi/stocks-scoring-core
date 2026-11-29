using System;
using InnoAndLogic.Scoring.Rules.Common;
using Xunit;

namespace InnoAndLogic.Scoring.Rules.Tests.Common;

public class MonthEndTests {
    [Theory]
    [InlineData("2026-11-28", "2026-10-31")] // LLD 10.2: live example
    [InlineData("2024-03-31", "2024-02-29")] // LLD 10.2: a month's last day still takes the previous month (O-8), leap year
    [InlineData("2026-03-01", "2026-02-28")] // a month's first day
    [InlineData("2026-01-15", "2025-12-31")] // across a year end
    [InlineData("2023-03-15", "2023-02-28")] // non-leap February
    [InlineData("2026-05-31", "2026-04-30")] // 30-day previous month
    public void Target_IsTheLastDayOfThePreviousMonth(string scoringDate, string expectedTarget) {
        Assert.Equal(DateOnly.Parse(expectedTarget), MonthEnd.Target(DateOnly.Parse(scoringDate)));
    }

    [Fact]
    public void Target_IsAlwaysStrictlyBeforeTheScoringDate() {
        DateOnly scoringDate = new(2025, 1, 1);
        for (int day = 0; day < 800; day++) {
            DateOnly date = scoringDate.AddDays(day);
            Assert.True(MonthEnd.Target(date) < date);
        }
    }

    [Fact]
    public void Target_ForTheFirstRepresentableMonth_Throws() {
        Assert.Throws<ArgumentOutOfRangeException>(() => MonthEnd.Target(new DateOnly(1, 1, 15)));
    }

    [Theory]
    [InlineData("2026-10-31", true)]   // on the target
    [InlineData("2026-10-24", true)]   // 7 days before
    [InlineData("2026-10-23", false)]  // 8 days before
    [InlineData("2026-11-01", false)]  // after the target
    public void IsWithinLag_AcceptsRatesUpToTheLagBeforeTheTarget(string rateDate, bool expected) {
        Assert.Equal(expected, MonthEnd.IsWithinLag(DateOnly.Parse(rateDate), DateOnly.Parse("2026-10-31"), maxLagDays: 7));
    }
}
