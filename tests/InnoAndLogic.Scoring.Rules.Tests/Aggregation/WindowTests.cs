using System.Collections.Generic;
using InnoAndLogic.Scoring.Rules.Aggregation;
using InnoAndLogic.Scoring.Rules.Input;
using Xunit;
using static InnoAndLogic.Scoring.Rules.Tests.Support.TestInputs;

namespace InnoAndLogic.Scoring.Rules.Tests.Aggregation;

public class WindowTests {
    private static List<AnnualYear> Years(params string[] yearEnds) {
        List<AnnualYear> years = new();
        foreach (string yearEnd in yearEnds)
            years.Add(Year(yearEnd));
        return years;
    }

    [Fact]
    public void Select_WithSevenValidYears_KeepsTheFiveNewest() {
        List<AnnualYear> years = Years("2025-12-31", "2024-12-31", "2023-12-31", "2022-12-31", "2021-12-31", "2020-12-31", "2019-12-31");

        IReadOnlyList<AnnualYear> window = Window.Select(years, windowYears: 5);

        Assert.Equal(5, window.Count);
        Assert.Equal(Date("2025-12-31"), window[0].YearEnd);
        Assert.Equal(Date("2021-12-31"), window[4].YearEnd);
    }

    [Fact]
    public void Select_SkipsYearsInvalidForEveryFigureAndReachesFurtherBack() {
        List<AnnualYear> years = Years("2025-12-31", "2024-12-31", "2023-12-31");
        years[1] = years[1] with { ValidForNetCashFlow = false, ValidForOwnerEarnings = false };

        IReadOnlyList<AnnualYear> window = Window.Select(years, windowYears: 2);

        Assert.Equal(2, window.Count);
        Assert.Equal(Date("2025-12-31"), window[0].YearEnd);
        Assert.Equal(Date("2023-12-31"), window[1].YearEnd);
    }

    [Fact]
    public void Select_KeepsAYearValidForOwnerEarningsOnly() {
        List<AnnualYear> years = Years("2025-12-31");
        years[0] = years[0] with { ValidForNetCashFlow = false };

        Assert.Single(Window.Select(years, windowYears: 5));
    }

    [Fact]
    public void Select_KeepsAYearValidForNetCashFlowOnly() {
        List<AnnualYear> years = Years("2025-12-31");
        years[0] = years[0] with { ValidForOwnerEarnings = false };

        Assert.Single(Window.Select(years, windowYears: 5));
    }

    [Fact]
    public void Select_WithFewerYearsThanTheWindow_KeepsAllValidOnes() {
        List<AnnualYear> years = Years("2025-12-31", "2024-12-31", "2023-12-31");
        years[2] = years[2] with { ValidForNetCashFlow = false, ValidForOwnerEarnings = false };

        Assert.Equal(2, Window.Select(years, windowYears: 5).Count);
    }

    [Fact]
    public void Select_WithNoYears_IsEmpty() {
        Assert.Empty(Window.Select(new List<AnnualYear>(), windowYears: 5));
    }

    [Fact]
    public void Select_WithTheMoatWindow_KeepsEightYears() {
        List<AnnualYear> years = Years("2025-12-31", "2024-12-31", "2023-12-31", "2022-12-31", "2021-12-31",
            "2020-12-31", "2019-12-31", "2018-12-31", "2017-12-31");

        Assert.Equal(8, Window.Select(years, windowYears: 8).Count);
    }
}
