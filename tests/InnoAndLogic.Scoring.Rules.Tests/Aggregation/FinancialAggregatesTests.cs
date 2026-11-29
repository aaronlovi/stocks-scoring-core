using System.Collections.Generic;
using InnoAndLogic.Scoring.Rules.Aggregation;
using InnoAndLogic.Scoring.Rules.Common;
using InnoAndLogic.Scoring.Rules.Input;
using InnoAndLogic.Scoring.Rules.Options;
using Xunit;
using static InnoAndLogic.Scoring.Rules.Tests.Support.TestInputs;

namespace InnoAndLogic.Scoring.Rules.Tests.Aggregation;

public class FinancialAggregatesTests {
    private static readonly AggregationRules Rules = new();

    // Bank() years: NI to common 90, dividends 20, no issuance, equity 1,000 on every sheet.

    private static FinancialYearFigures YearFiguresOf(CompanyInput input, int index) =>
        FinancialAggregates.YearFigures(input.FinancialYears[index], input.Years[index], input.AnnualBalanceSheets, input.ExcludeAociFromEconomicEarnings, Rules);

    private static FinancialFigures FiguresOf(CompanyInput input) => Aggregator.Aggregate(input, Rules).Value!.Financial!;

    private static CompanyInput WithSheet(CompanyInput input, int index, BalanceSheet sheet) {
        List<BalanceSheet> sheets = new(input.AnnualBalanceSheets);
        sheets[index] = sheet;
        return input with { AnnualBalanceSheets = sheets };
    }

    private static CompanyInput WithFinancialYear(CompanyInput input, int index, FinancialYear year) {
        List<FinancialYear> years = new(input.FinancialYears);
        years[index] = year;
        return input with { FinancialYears = years };
    }

    private static CompanyInput WithYear(CompanyInput input, int index, AnnualYear year) {
        List<AnnualYear> years = new(input.Years);
        years[index] = year;
        return input with { Years = years };
    }

    // --- per year ---

    [Fact]
    public void YearFigures_ComputeEconomicEarningsFromTheEquityChange() {
        CompanyInput input = Bank("2025-12-31", "2024-12-31");
        input = WithSheet(input, 0, input.AnnualBalanceSheets[0] with { Equity = 1_100m });
        input = WithYear(input, 0, input.Years[0] with { NetCommonIssuance = 30m, NetPreferredIssuance = 5m });

        FinancialYearFigures year = YearFiguresOf(input, 0);

        Assert.Equal(1_100m - 1_000m + 20m - 30m - 5m, year.EconomicEarnings);
        Assert.Equal(90m, year.NetIncome);
        Assert.Equal(1_050m, year.AverageCommonEquity);
    }

    [Fact]
    public void YearFigures_SubtractSaleGainsFromBothEarnings() {
        CompanyInput input = Bank("2025-12-31", "2024-12-31");
        input = WithFinancialYear(input, 0, input.FinancialYears[0] with { SaleGains = 15m });

        FinancialYearFigures year = YearFiguresOf(input, 0);

        Assert.Equal(75m, year.NetIncome);
        Assert.Equal(5m, year.EconomicEarnings);
    }

    [Fact]
    public void YearFigures_WithAociExcluded_LeaveOutTheAociChange() {
        CompanyInput input = Bank("2025-12-31", "2024-12-31") with { ExcludeAociFromEconomicEarnings = true };
        input = WithSheet(input, 0, input.AnnualBalanceSheets[0] with { Equity = 900m, Aoci = -150m });
        input = WithSheet(input, 1, input.AnnualBalanceSheets[1] with { Aoci = -50m });

        Assert.Equal(900m - 1_000m - (-150m - -50m) + 20m, YearFiguresOf(input, 0).EconomicEarnings);
    }

    [Fact]
    public void YearFigures_WithAociIncluded_KeepTheAociChange() {
        CompanyInput input = Bank("2025-12-31", "2024-12-31") with { ExcludeAociFromEconomicEarnings = false };
        input = WithSheet(input, 0, input.AnnualBalanceSheets[0] with { Equity = 900m, Aoci = -150m });
        input = WithSheet(input, 1, input.AnnualBalanceSheets[1] with { Aoci = -50m });

        Assert.Equal(900m - 1_000m + 20m, YearFiguresOf(input, 0).EconomicEarnings);
    }

    [Fact]
    public void YearFigures_WithAociMissingOnOneSheet_CountNoAociChange() {
        CompanyInput input = Bank("2025-12-31", "2024-12-31") with { ExcludeAociFromEconomicEarnings = true };
        input = WithSheet(input, 0, input.AnnualBalanceSheets[0] with { Equity = 900m, Aoci = -150m });

        Assert.Equal(900m - 1_000m + 20m, YearFiguresOf(input, 0).EconomicEarnings);
    }

    [Fact]
    public void YearFigures_UseTheOverrideWhenTheGuardFired() {
        CompanyInput input = Bank("2025-12-31", "2024-12-31");
        input = WithFinancialYear(input, 0, input.FinancialYears[0] with {
            HasEconomicEarningsOverride = true, EconomicEarningsOverride = 333m, SaleGains = 3m,
        });

        Assert.Equal(330m, YearFiguresOf(input, 0).EconomicEarnings);
    }

    [Fact]
    public void YearFigures_WithANullOverride_HaveNoEconomicEarnings() {
        CompanyInput input = Bank("2025-12-31", "2024-12-31");
        input = WithFinancialYear(input, 0, input.FinancialYears[0] with { HasEconomicEarningsOverride = true, EconomicEarningsOverride = null });

        Assert.Null(YearFiguresOf(input, 0).EconomicEarnings);
    }

    [Fact]
    public void YearFigures_InAResetYear_HaveNoEconomicEarnings() {
        CompanyInput input = Bank("2025-12-31", "2024-12-31");
        input = WithFinancialYear(input, 0, input.FinancialYears[0] with {
            EconomicEarningsUsable = false, HasEconomicEarningsOverride = true, EconomicEarningsOverride = 50m,
        });

        Assert.Null(YearFiguresOf(input, 0).EconomicEarnings);
        Assert.Equal(90m, YearFiguresOf(input, 0).NetIncome);
    }

    [Fact]
    public void YearFigures_SubtractTheSmallerPreferredFromBothSheets() {
        CompanyInput input = Bank("2025-12-31", "2024-12-31");
        input = WithSheet(input, 0, input.AnnualBalanceSheets[0] with { PreferredValue = 100m });
        input = WithSheet(input, 1, input.AnnualBalanceSheets[1] with { PreferredValue = 60m });

        Assert.Equal(940m, YearFiguresOf(input, 0).AverageCommonEquity);
    }

    [Fact]
    public void YearFigures_WithAOneSidedPreferred_SubtractNone() {
        CompanyInput input = Bank("2025-12-31", "2024-12-31");
        input = WithSheet(input, 0, input.AnnualBalanceSheets[0] with { PreferredValue = 100m });

        Assert.Equal(1_000m, YearFiguresOf(input, 0).AverageCommonEquity);
    }

    [Fact]
    public void YearFigures_WithoutAnOpening_UseClosingLessItsPreferredAndHaveNoEconomicEarnings() {
        CompanyInput input = Bank("2025-12-31");
        input = WithSheet(input, 0, input.AnnualBalanceSheets[0] with { PreferredValue = 100m });

        FinancialYearFigures year = YearFiguresOf(input, 0);

        Assert.Equal(900m, year.AverageCommonEquity);
        Assert.Null(year.EconomicEarnings);
    }

    [Fact]
    public void YearFigures_WithAnOpeningWithoutEquity_TreatItAsNoOpening() {
        CompanyInput input = Bank("2025-12-31", "2024-12-31");
        input = WithSheet(input, 1, input.AnnualBalanceSheets[1] with { Equity = null });

        FinancialYearFigures year = YearFiguresOf(input, 0);

        Assert.Equal(1_000m, year.AverageCommonEquity);
        Assert.Null(year.EconomicEarnings);
    }

    [Fact]
    public void YearFigures_WithoutClosingEquity_HaveNoEquityAndNoEconomicEarnings() {
        CompanyInput input = Bank("2025-12-31", "2024-12-31");
        input = WithSheet(input, 0, input.AnnualBalanceSheets[0] with { Equity = null });

        FinancialYearFigures year = YearFiguresOf(input, 0);

        Assert.Null(year.AverageCommonEquity);
        Assert.Null(year.EconomicEarnings);
    }

    [Fact]
    public void YearFigures_WithoutNetIncomeToCommon_HaveNoNetIncome() {
        CompanyInput input = Bank("2025-12-31", "2024-12-31");
        input = WithFinancialYear(input, 0, input.FinancialYears[0] with { NetIncomeToCommon = null });

        Assert.Null(YearFiguresOf(input, 0).NetIncome);
    }

    // --- aggregates ---

    private static CompanyInput FourYearBank() => Bank("2025-12-31", "2024-12-31", "2023-12-31", "2022-12-31");

    [Fact]
    public void Compute_ForAnOrdinaryCompany_IsNull() {
        Assert.Null(Aggregator.Aggregate(Company("2025-12-31", "2024-12-31"), Rules).Value!.Financial);
    }

    [Fact]
    public void Compute_TakesOnlyWindowYears() {
        CompanyInput input = FourYearBank();

        FinancialFigures figures = Aggregator.Aggregate(input, Rules with { WindowYears = 3 }).Value!.Financial!;

        Assert.Equal(3, figures.Years.Count);
        Assert.Equal(Date("2023-12-31"), figures.Years[2].YearEnd);
    }

    [Fact]
    public void Compute_AveragesTheEarnings() {
        FinancialFigures figures = FiguresOf(FourYearBank());

        Assert.Equal(90m, figures.AverageNetIncome);
        Assert.Equal(20m, figures.AverageEconomicEarnings);   // the oldest year has no opening
        Assert.Equal(20m, figures.AverageCommonDividends);
        Assert.Equal(20m, figures.LowerEarnings);
        Assert.Equal(1m, figures.Payout);
    }

    [Fact]
    public void Compute_WithFewerThanTheMinimumYears_LeavesTheAveragesNull() {
        FinancialFigures figures = FiguresOf(Bank("2025-12-31", "2024-12-31"));

        Assert.Null(figures.AverageNetIncome);
        Assert.Null(figures.AverageEconomicEarnings);
        Assert.Null(figures.AverageCommonDividends);
        Assert.Null(figures.LowerEarnings);
        Assert.Null(figures.Payout);
    }

    [Fact]
    public void Compute_ForABank_TakesALowerLatestNetIncome() {
        CompanyInput input = FourYearBank() with { NewestReportDate = Date("2026-03-31") };
        input = WithFinancialYear(input, 0, input.FinancialYears[0] with { NetIncomeToCommon = 10m });

        FinancialFigures figures = FiguresOf(input);

        Assert.Equal(10m, figures.LatestNetIncome);
        Assert.Equal(10m, figures.LowerEarnings);
    }

    [Fact]
    public void Compute_ForAnInsurer_IgnoresTheLatestNetIncomeInLowerEarnings() {
        CompanyInput input = FourYearBank() with { Group = FinancialGroup.Insurer };
        input = WithFinancialYear(input, 0, input.FinancialYears[0] with { NetIncomeToCommon = 10m });

        Assert.Equal(20m, FiguresOf(input).LowerEarnings);
    }

    [Fact]
    public void Compute_WhenTheNewestReportIsTooOld_HasNoLatestNetIncome() {
        CompanyInput input = FourYearBank() with { NewestReportDate = Date("2025-12-31").AddDays(461) };
        input = WithFinancialYear(input, 0, input.FinancialYears[0] with { NetIncomeToCommon = 10m });

        FinancialFigures figures = FiguresOf(input);

        Assert.Null(figures.LatestNetIncome);
        Assert.Equal(20m, figures.LowerEarnings);
    }

    [Fact]
    public void Compute_WhenTheNewestYearHasNoFinancialYear_HasNoLatestNetIncome() {
        CompanyInput input = FourYearBank();
        input = input with { FinancialYears = new List<FinancialYear> { input.FinancialYears[1], input.FinancialYears[2], input.FinancialYears[3] } };

        Assert.Null(FiguresOf(input).LatestNetIncome);
    }

    [Fact]
    public void Compute_WithOneAverageMissing_LeavesLowerEarningsNull() {
        CompanyInput input = FourYearBank();
        for (int i = 0; i < 4; i++)
            input = WithFinancialYear(input, i, input.FinancialYears[i] with { EconomicEarningsUsable = false });

        FinancialFigures figures = FiguresOf(input);

        Assert.Equal(90m, figures.AverageNetIncome);
        Assert.Null(figures.LowerEarnings);
        Assert.Null(figures.Payout);
    }

    [Fact]
    public void Compute_WithNonPositiveLowerEarnings_LeavesPayoutNull() {
        CompanyInput input = FourYearBank();
        for (int i = 0; i < 4; i++)
            input = WithFinancialYear(input, i, input.FinancialYears[i] with { NetIncomeToCommon = -5m });

        FinancialFigures figures = FiguresOf(input);

        Assert.Equal(-5m, figures.LowerEarnings);
        Assert.Null(figures.Payout);
    }

    [Fact]
    public void Compute_TheRoesNeedThreeMatchedYears() {
        FinancialFigures threeYears = FiguresOf(FourYearBank());
        FinancialFigures twoYears = FiguresOf(Bank("2025-12-31", "2024-12-31", "2023-12-31"));

        Assert.Equal(9m, threeYears.RoeNetIncome.Value);      // 4 × 90 ÷ 4,000
        Assert.Equal(2m, threeYears.RoeEconomic.Value);       // 3 × 20 ÷ 3,000
        Assert.Equal(3, twoYears.RoeNetIncome.EnteringYears);
        Assert.Null(twoYears.RoeEconomic.Value);              // 2 matched years
        Assert.Equal(2, twoYears.RoeEconomic.EnteringYears);
    }

    [Theory]
    [InlineData(1_000, 0)]       // ROE well below 3% → clamp at 0
    [InlineData(2_000, 3)]       // ROE far above 24% → clamp at 3
    public void Compute_ClampsTheBookMultiple(int earnings, int expectedMultiple) {
        CompanyInput input = FourYearBank();
        for (int i = 0; i < 4; i++) {
            decimal netIncome = earnings == 1_000 ? 1m : 2_000m;
            input = WithFinancialYear(input, i, input.FinancialYears[i] with { HasEconomicEarningsOverride = true, EconomicEarningsOverride = netIncome, NetIncomeToCommon = netIncome });
        }

        Assert.Equal(expectedMultiple, FiguresOf(input).BookMultiple);
    }

    [Fact]
    public void Compute_BookMultipleBetweenTheClamps_IsLinear() {
        CompanyInput input = FourYearBank();
        for (int i = 0; i < 4; i++)
            input = WithFinancialYear(input, i, input.FinancialYears[i] with { HasEconomicEarningsOverride = true, EconomicEarningsOverride = 100m, NetIncomeToCommon = 170m });

        Assert.Equal(1m, FiguresOf(input).BookMultiple);       // (min(17, 10) − 3) ÷ 7
    }

    [Fact]
    public void Compute_WithARoeSignFail_HasNoBookMultiple() {
        CompanyInput input = FourYearBank();
        input = WithSheet(input, 2, input.AnnualBalanceSheets[2] with { Equity = -5_000m });

        FinancialFigures figures = FiguresOf(input);

        Assert.True(figures.RoeNetIncome.SignFail);
        Assert.Null(figures.BookMultiple);
    }

    [Fact]
    public void Compute_Quality_IsEconomicOverNetIncome() {
        FinancialFigures figures = FiguresOf(FourYearBank());

        Assert.Equal(60m / 270m, figures.Quality);
        Assert.Equal(3, figures.QualityYears);
        Assert.False(figures.QualityDenominatorNonPositive);
    }

    [Fact]
    public void Compute_QualityWithANonPositiveNetIncomeSum_IsFlagged() {
        CompanyInput input = FourYearBank();
        for (int i = 0; i < 4; i++)
            input = WithFinancialYear(input, i, input.FinancialYears[i] with { NetIncomeToCommon = 0m });

        FinancialFigures figures = FiguresOf(input);

        Assert.Null(figures.Quality);
        Assert.True(figures.QualityDenominatorNonPositive);
    }

    [Fact]
    public void Compute_QualityWithFewerThanThreeYears_IsNullAndNotFlagged() {
        FinancialFigures figures = FiguresOf(Bank("2025-12-31", "2024-12-31", "2023-12-31"));

        Assert.Null(figures.Quality);
        Assert.Equal(2, figures.QualityYears);
        Assert.False(figures.QualityDenominatorNonPositive);
    }

    [Fact]
    public void Compute_Growth_IsTheGeometricMeanOfTheYearlyFactors() {
        // each year: EE 20, average equity 1,000 → factor 1 + 20 ÷ max(250, 990)
        FinancialFigures figures = FiguresOf(FourYearBank());

        Assert.Equal(3, figures.GrowthYears);
        Assert.InRange(figures.Growth!.Value - 20m / 990m, -1e-12m, 1e-12m);
    }

    [Fact]
    public void Compute_GrowthFactorsHaveAFloor() {
        CompanyInput input = FourYearBank();
        for (int i = 0; i < 4; i++)
            input = WithFinancialYear(input, i, input.FinancialYears[i] with { HasEconomicEarningsOverride = true, EconomicEarningsOverride = -5_000m });

        Assert.InRange(FiguresOf(input).Growth!.Value - -0.99m, -1e-12m, 1e-12m);
    }

    [Fact]
    public void Compute_GrowthWithLargeEarnings_UsesAQuarterOfEquity() {
        CompanyInput input = FourYearBank();
        for (int i = 0; i < 4; i++)
            input = WithFinancialYear(input, i, input.FinancialYears[i] with { HasEconomicEarningsOverride = true, EconomicEarningsOverride = 1_000_000m });

        // factor 1 + 1,000,000 ÷ 250 = 4,001 each year: overflow-free over the window
        Assert.InRange(FiguresOf(input).Growth!.Value - 4_000m, -1e-9m, 1e-9m);
    }

    [Fact]
    public void Compute_GrowthWithFewerThanThreeYears_IsNull() {
        FinancialFigures figures = FiguresOf(Bank("2025-12-31", "2024-12-31", "2023-12-31"));

        Assert.Null(figures.Growth);
        Assert.Equal(2, figures.GrowthYears);
    }

    [Fact]
    public void Compute_ConsistencyForABank_NeedsTenPercent() {
        CompanyInput input = FourYearBank();
        input = WithFinancialYear(input, 0, input.FinancialYears[0] with { HasEconomicEarningsOverride = true, EconomicEarningsOverride = 100m });

        FinancialFigures figures = FiguresOf(input);

        Assert.Equal(3, figures.ConsistencyYears);             // the oldest year has no opening, so no economic earnings
        Assert.Equal(1, figures.ConsistencyPassingYears);
    }

    [Fact]
    public void Compute_ConsistencyForAnInsurer_NeedsPositiveEarnings() {
        CompanyInput input = FourYearBank() with { Group = FinancialGroup.Insurer };
        input = WithFinancialYear(input, 3, input.FinancialYears[3] with { HasEconomicEarningsOverride = true, EconomicEarningsOverride = 0m });

        FinancialFigures figures = FiguresOf(input);

        Assert.Equal(4, figures.ConsistencyYears);
        Assert.Equal(3, figures.ConsistencyPassingYears);
    }

    [Fact]
    public void Compute_ConsistencyLooksAtTheFiveNewestYearsAtMost() {
        CompanyInput input = Bank("2025-12-31", "2024-12-31", "2023-12-31", "2022-12-31", "2021-12-31", "2020-12-31", "2019-12-31");

        FinancialFigures figures = Aggregator.Aggregate(input, Rules with { WindowYears = 7 }).Value!.Financial!;

        Assert.Equal(5, figures.ConsistencyYears);
    }

    [Fact]
    public void Compute_EquityToAssets_UsesTheNetAssets() {
        CompanyInput input = FourYearBank() with { LatestAnnualTotalAssets = 12_000m, LatestAnnualSeparateAccountAssets = 2_000m };

        FinancialFigures figures = FiguresOf(input);

        Assert.Equal(10m, figures.EquityToAssetsPct);
        Assert.False(figures.NetAssetsNonPositive);
    }

    [Fact]
    public void Compute_EquityToAssetsWithNonPositiveNetAssets_IsFlagged() {
        CompanyInput input = FourYearBank() with { LatestAnnualTotalAssets = 2_000m, LatestAnnualSeparateAccountAssets = 2_000m };

        FinancialFigures figures = FiguresOf(input);

        Assert.Null(figures.EquityToAssetsPct);
        Assert.True(figures.NetAssetsNonPositive);
    }

    [Fact]
    public void Compute_EquityToAssetsWithoutAssets_IsNull() {
        FinancialFigures figures = FiguresOf(FourYearBank() with { LatestAnnualTotalAssets = null });

        Assert.Null(figures.EquityToAssetsPct);
        Assert.False(figures.NetAssetsNonPositive);
    }

    [Fact]
    public void Compute_TangibleCommonEquity_LeavesOutPreferredGoodwillAndIntangibles() {
        CompanyInput input = FourYearBank();
        input = input with { LatestBalanceSheet = input.LatestBalanceSheet with { Goodwill = 100m, Intangibles = 50m } };
        input = WithSheet(input, 0, input.AnnualBalanceSheets[0] with { PreferredValue = 30m });

        Assert.Equal(1_000m - 30m - 100m - 50m, FiguresOf(input).TangibleCommonEquity);
    }

    [Fact]
    public void Compute_TangibleCommonEquity_UsesTheGuardsIntangibles() {
        CompanyInput input = FourYearBank() with { TangibleEquityIntangibles = 0m };
        input = input with { LatestBalanceSheet = input.LatestBalanceSheet with { Intangibles = 600m } };

        CompanyFigures figures = Aggregator.Aggregate(input, Rules).Value!;

        Assert.Equal(1_000m, figures.Financial!.TangibleCommonEquity);
        Assert.Equal(400m, figures.BookValue);
    }

    [Fact]
    public void Compute_TangibleCommonEquityWithoutEquity_IsNull() {
        CompanyInput input = FourYearBank();
        input = input with { LatestBalanceSheet = input.LatestBalanceSheet with { Equity = null } };

        Assert.Null(FiguresOf(input).TangibleCommonEquity);
    }
}
