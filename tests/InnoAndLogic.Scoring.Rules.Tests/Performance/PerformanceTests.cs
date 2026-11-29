using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Text.Json;
using InnoAndLogic.Scoring.Rules.Aggregation;
using InnoAndLogic.Scoring.Rules.Common;
using InnoAndLogic.Scoring.Rules.Evaluation;
using InnoAndLogic.Scoring.Rules.Input;
using InnoAndLogic.Scoring.Rules.Options;
using Xunit;
using Xunit.Abstractions;
using static InnoAndLogic.Scoring.Rules.Tests.Support.TestInputs;

namespace InnoAndLogic.Scoring.Rules.Tests.Performance;

/// <summary>Task C21 (LLD 13.2): 14,000 synthetic companies through both stages, single-threaded, in under 14 s.</summary>
public class PerformanceTests {
    private const int CompanyCount = 14_000;
    private static readonly TimeSpan Limit = TimeSpan.FromSeconds(14);

    private readonly ITestOutputHelper _output;

    public PerformanceTests(ITestOutputHelper output) => _output = output;

    /// <summary>One company's inputs for both stages.</summary>
    /// <param name="Input">Stage 1's input.</param>
    /// <param name="Market">Stage 2's input.</param>
    private sealed record Company(CompanyInput Input, MarketInput Market);

    [Fact]
    public void BothStages_For14000SyntheticCompanies_FinishWithinFourteenSeconds() {
        List<Company> companies = Generate(CompanyCount, seed: 42);
        AggregationRules aggregationRules = new();
        EvaluationRules evaluationRules = new();
        for (int i = 0; i < 200; i++)
            Score(companies[i], aggregationRules, evaluationRules);   // warm-up

        int scored = 0;
        int financial = 0;
        int[] companiesByScore = new int[17];
        Stopwatch clock = Stopwatch.StartNew();
        foreach (Company company in companies) {
            ScoreResult score = Score(company, aggregationRules, evaluationRules);
            scored++;
            companiesByScore[score.Score]++;
            if (score.Scorecard != Scorecard.Ordinary)
                financial++;
        }
        clock.Stop();

        int distinctScores = 0;
        foreach (int companiesWithScore in companiesByScore) {
            if (companiesWithScore > 0)
                distinctScores++;
        }
        _output.WriteLine("companies by score 0..16: " + string.Join(" ", companiesByScore));
        Assert.True(distinctScores >= 6, "the synthetic companies should spread over the scores, not fail early");

        _output.WriteLine($"{scored} companies ({financial} financial) in {clock.Elapsed.TotalMilliseconds:F0} ms, "
            + $"{clock.Elapsed.TotalMilliseconds * 1000 / scored:F1} µs each; limit {Limit.TotalSeconds} s");
        Assert.Equal(CompanyCount, scored);
        Assert.InRange(financial, CompanyCount / 20, CompanyCount / 5);
        Assert.True(clock.Elapsed < Limit, $"{clock.Elapsed} is over the {Limit} limit");
    }

    [Fact]
    public void FiguresJsonRoundTrip_For14000SyntheticCompanies_IsMeasured() {
        List<Company> companies = Generate(CompanyCount, seed: 7);
        List<CompanyFigures> figures = new(companies.Count);
        foreach (Company company in companies)
            figures.Add(Aggregator.Aggregate(company.Input, new AggregationRules()).Value!);
        JsonSerializerOptions camelCase = new(JsonSerializerDefaults.Web);

        Stopwatch clock = Stopwatch.StartNew();
        long bytes = 0;
        foreach (CompanyFigures item in figures) {
            string json = JsonSerializer.Serialize(item, camelCase);
            bytes += json.Length;
            _ = JsonSerializer.Deserialize<CompanyFigures>(json, camelCase);
        }
        clock.Stop();

        _output.WriteLine($"JSON round trip of {figures.Count} figures in {clock.Elapsed.TotalMilliseconds:F0} ms, average {bytes / figures.Count} characters");
        Assert.True(clock.Elapsed < Limit);
    }

    private static ScoreResult Score(Company company, AggregationRules aggregationRules, EvaluationRules evaluationRules) {
        Result<CompanyFigures> figures = Aggregator.Aggregate(company.Input, aggregationRules);
        Assert.True(figures.IsSuccess, figures.ErrorMessage);
        Result<ScoreResult> score = Evaluator.Evaluate(figures.Value!, company.Market, evaluationRules);
        Assert.True(score.IsSuccess, score.ErrorMessage);
        return score.Value!;
    }

    /// <summary>
    /// Deterministic synthetic companies: 6 years and 7 annual sheets each, figures varied around realistic sizes, some
    /// missing values, about 10% in a financial group, and half priced in another currency with rates.
    /// </summary>
    private static List<Company> Generate(int count, int seed) {
        Random random = new(seed);
        string[] yearEnds = { "2025-12-31", "2024-12-31", "2023-12-31", "2022-12-31", "2021-12-31", "2020-12-31" };
        FinancialGroup[] groups = { FinancialGroup.Bank, FinancialGroup.Lender, FinancialGroup.Insurer, FinancialGroup.Investment };
        List<Company> companies = new(count);

        for (int index = 0; index < count; index++) {
            decimal scale = (decimal)(random.Next(1, 10_000)) * 1_000_000m;
            List<AnnualYear> years = new();
            List<BalanceSheet> sheets = new();
            List<FinancialYear> financialYears = new();
            FinancialGroup group = random.Next(10) == 0 ? groups[random.Next(groups.Length)] : FinancialGroup.None;

            for (int i = 0; i < yearEnds.Length; i++) {
                decimal factor = 1m - i * 0.05m;
                years.Add(Year(yearEnds[i]) with {
                    NetIncome = Vary(random, scale * 0.08m * factor),
                    ReportedOperatingCashFlow = random.Next(20) == 0 ? null : Vary(random, scale * 0.12m * factor),
                    DepreciationAndAmortization = Vary(random, scale * 0.04m),
                    CapexPurchases = random.Next(25) == 0 ? null : Vary(random, scale * 0.05m),
                    PpeSales = random.Next(3) == 0 ? Vary(random, scale * 0.01m) : 0m,
                    ChangeInCash = random.Next(15) == 0 ? null : Vary(random, scale * 0.02m) - scale * 0.01m,
                    NetDebtIssuance = Vary(random, scale * 0.01m) - scale * 0.005m,
                    NetCommonIssuance = -Vary(random, scale * 0.005m),
                    DividendsPaid = Vary(random, scale * 0.03m),
                });
                financialYears.Add(FinancialYearFor(yearEnds[i]) with {
                    NetIncomeToCommon = Vary(random, scale * 0.07m * factor),
                    CommonDividends = Vary(random, scale * 0.03m),
                });
            }
            for (int i = 0; i < yearEnds.Length; i++)
                sheets.Add(SheetFor(random, yearEnds[i], scale * (1.2m - i * 0.06m)));
            sheets.Add(SheetFor(random, "2019-12-31", scale * 0.84m));

            CompanyInput input = new(
                CompanyKey: "P" + index,
                ReportingCurrency: random.Next(2) == 0 ? "USD" : "CAD",
                Group: group,
                ExcludeAociFromEconomicEarnings: group is FinancialGroup.Bank or FinancialGroup.Lender,
                Years: years,
                AnnualBalanceSheets: sheets,
                LatestBalanceSheet: sheets[0],
                NewestReportDate: Date("2026-03-31"),
                FinancialYears: group == FinancialGroup.None ? Array.Empty<FinancialYear>() : financialYears,
                LatestAnnualTotalAssets: group == FinancialGroup.None ? null : scale * 12m,
                LatestAnnualSeparateAccountAssets: null,
                TangibleEquityIntangibles: null);

            bool cadPrice = random.Next(2) == 0;
            MarketInput market = Market(price: (decimal)random.Next(100, 20_000) / 100m, shares: random.Next(10, 2_000) * 1_000_000L) with {
                PriceCurrency = cadPrice ? "CAD" : "USD",
                ReportingToPrice = Rate(cadPrice ? 1.39m : 0.72m, "2026-10-30"),
                UsdToPrice = cadPrice ? Rate(1.39m, "2026-10-30") : null,
            };
            companies.Add(new Company(input, market));
        }
        return companies;
    }

    private static BalanceSheet SheetFor(Random random, string reportDate, decimal equity) => Sheet(reportDate) with {
        Equity = Vary(random, equity),
        Goodwill = Vary(random, equity * 0.1m),
        LongTermDebt = Vary(random, equity * 0.3m),
        RetainedEarnings = Vary(random, equity * 0.4m),
        Aoci = Vary(random, equity * 0.01m) - equity * 0.005m,
    };

    /// <summary><paramref name="value"/> times a factor between 0.5 and 1.5, rounded to whole units.</summary>
    private static decimal Vary(Random random, decimal value) =>
        decimal.Round(value * (0.5m + random.Next(0, 1000) / 1000m));
}
