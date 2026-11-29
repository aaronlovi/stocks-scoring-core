using System;
using System.Collections.Generic;
using InnoAndLogic.Scoring.Data.Fx;
using InnoAndLogic.Scoring.Rules.Input;
using Xunit;

namespace InnoAndLogic.Scoring.Data.Tests.Fx;

public class FxRateSnapshotTests {
    private static readonly DateOnly Target = new(2026, 10, 31);

    private static FxRateRow Boc(string currency, decimal rate, string date = "2026-10-30") =>
        new(DateOnly.Parse(date), currency, "CAD", rate, FxSources.BankOfCanada);

    private static FxRateRow Frankfurter(string currency, decimal cadToCurrency, string date = "2026-10-30") =>
        new(DateOnly.Parse(date), "CAD", currency, cadToCurrency, FxSources.Frankfurter);

    private static FxRateSnapshot Snapshot(params FxRateRow[] rows) => FxRateSnapshot.Create(Target, maxLagDays: 7, rows);

    [Fact]
    public void Get_ToCad_IsTheBankOfCanadaRate() {
        FxConversion? usd = Snapshot(Boc("USD", 1.396m)).Get("USD", "CAD");

        Assert.Equal(new FxConversion(1.396m, new DateOnly(2026, 10, 30), "boc"), usd);
    }

    [Fact]
    public void Get_FromCad_IsTheInverse() {
        Assert.Equal(1m / 1.396m, Snapshot(Boc("USD", 1.396m)).Get("CAD", "USD")!.Rate);
    }

    [Fact]
    public void Get_InvertsAFrankfurterRow() {
        FxConversion? eur = Snapshot(Frankfurter("EUR", 0.64m)).Get("EUR", "CAD");

        Assert.Equal(1m / 0.64m, eur!.Rate);
        Assert.Equal("frankfurter-ecb", eur.Source);
    }

    [Fact]
    public void Get_PrefersTheBankOfCanadaOverFrankfurter() {
        Assert.Equal(1.396m, Snapshot(Frankfurter("USD", 0.7m), Boc("USD", 1.396m)).Get("USD", "CAD")!.Rate);
    }

    [Fact]
    public void Get_CrossesThroughCadWithTheOlderDateAndBothSources() {
        FxRateSnapshot snapshot = Snapshot(Boc("USD", 1.4m, "2026-10-30"), Frankfurter("EUR", 0.625m, "2026-10-29"));

        FxConversion? eurToUsd = snapshot.Get("EUR", "USD");

        Assert.Equal((1m / 0.625m) / 1.4m, eurToUsd!.Rate);   // 1.6 CAD per EUR ÷ 1.4 CAD per USD
        Assert.Equal(new DateOnly(2026, 10, 29), eurToUsd.RateDate);
        Assert.Equal("frankfurter-ecb+boc", eurToUsd.Source);
    }

    [Fact]
    public void Get_CrossOfTwoBankOfCanadaLegs_NamesTheSourceOnce() {
        FxRateSnapshot snapshot = Snapshot(Boc("USD", 1.4m), Boc("AUD", 0.98m));

        Assert.Equal("boc", snapshot.Get("AUD", "USD")!.Source);
    }

    [Fact]
    public void Get_CadToCad_IsOne() {
        FxConversion? cad = Snapshot().Get("CAD", "CAD");

        Assert.Equal(1m, cad!.Rate);
        Assert.Equal(Target, cad.RateDate);
    }

    [Fact]
    public void Get_TheSameCurrency_IsOne() {
        Assert.Equal(1m, Snapshot().Get("USD", "USD")!.Rate);
    }

    [Fact]
    public void Get_WithoutALeg_IsNull() {
        FxRateSnapshot snapshot = Snapshot(Boc("USD", 1.4m));

        Assert.Null(snapshot.Get("EUR", "CAD"));
        Assert.Null(snapshot.Get("EUR", "USD"));
        Assert.Null(snapshot.Get("USD", "EUR"));
    }

    [Theory]
    [InlineData("2026-10-31", true)]   // on the target
    [InlineData("2026-10-24", true)]   // 7 days before
    [InlineData("2026-10-23", false)]  // 8 days before
    [InlineData("2026-11-02", false)]  // after the target
    public void Create_KeepsOnlyRatesWithinTheLagOfTheTarget(string rateDate, bool kept) {
        FxConversion? usd = Snapshot(Boc("USD", 1.4m, rateDate)).Get("USD", "CAD");

        Assert.Equal(kept, usd is not null);
    }

    [Fact]
    public void Create_WithAStaleBankOfCanadaRow_FallsBackToFrankfurter() {
        FxRateSnapshot snapshot = Snapshot(Boc("USD", 1.4m, "2026-10-20"), Frankfurter("USD", 0.7m, "2026-10-30"));

        Assert.Equal("frankfurter-ecb", snapshot.Get("USD", "CAD")!.Source);
    }

    [Fact]
    public void Create_WithTwoRowsForOneSource_KeepsTheNewest() {
        FxRateSnapshot snapshot = Snapshot(Boc("USD", 1.3m, "2026-10-27"), Boc("USD", 1.4m, "2026-10-30"));

        Assert.Equal(1.4m, snapshot.Get("USD", "CAD")!.Rate);
    }

    [Fact]
    public void Create_IgnoresRowsNotAgainstCadAndUnknownSources() {
        FxRateSnapshot snapshot = Snapshot(
            new FxRateRow(new DateOnly(2026, 10, 30), "USD", "EUR", 0.9m, FxSources.BankOfCanada),
            new FxRateRow(new DateOnly(2026, 10, 30), "USD", "CAD", 1.4m, "someone-else"));

        Assert.Null(snapshot.Get("USD", "EUR"));
        Assert.Null(snapshot.Get("USD", "CAD"));
    }

    [Fact]
    public void Target_IsTheMonthEndGiven() {
        Assert.Equal(Target, Snapshot().Target);
    }

    [Fact]
    public void Get_WithAMalformedCode_Throws() {
        Assert.Throws<ArgumentException>(() => Snapshot().Get("usd", "CAD"));
    }
}
