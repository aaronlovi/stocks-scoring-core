using System;
using System.Collections.Generic;
using System.Globalization;
using InnoAndLogic.Scoring.Rules.Math;
using Xunit;

namespace InnoAndLogic.Scoring.Rules.Tests.Math;

public class DecimalMathTests {
    [Fact]
    public void Median_WithAnOddCount_IsTheMiddleValue() {
        Assert.Equal(3m, DecimalMath.Median(new List<decimal> { 5m, 1m, 3m }));
    }

    [Fact]
    public void Median_WithAnEvenCount_IsTheMeanOfTheMiddleTwo() {
        Assert.Equal(2.5m, DecimalMath.Median(new List<decimal> { 4m, 1m, 3m, 2m }));
    }

    [Fact]
    public void Median_WithOneValue_IsThatValue() {
        Assert.Equal(-7m, DecimalMath.Median(new List<decimal> { -7m }));
    }

    [Fact]
    public void Median_WithDuplicates_CountsEachValue() {
        Assert.Equal(0m, DecimalMath.Median(new List<decimal> { 0m, 9m, 0m, 0m, 9m }));
    }

    [Fact]
    public void Median_DoesNotReorderTheInput() {
        List<decimal> values = new() { 3m, 1m, 2m };

        DecimalMath.Median(values);

        Assert.Equal(new List<decimal> { 3m, 1m, 2m }, values);
    }

    [Fact]
    public void Median_WithNoValues_Throws() {
        Assert.Throws<ArgumentException>(() => DecimalMath.Median(new List<decimal>()));
    }

    [Fact]
    public void MeanOrNull_DividesTheSumByTheCount() {
        Assert.Equal(2.5m, DecimalMath.MeanOrNull(10m, 4));
    }

    [Fact]
    public void MeanOrNull_WithAZeroCount_IsNull() {
        Assert.Null(DecimalMath.MeanOrNull(0m, 0));
    }

    [Fact]
    public void MeanOrNull_WithANegativeCount_Throws() {
        Assert.Throws<ArgumentOutOfRangeException>(() => DecimalMath.MeanOrNull(1m, -1));
    }

    // --- NthRoot (LLD 9, range-reduced as amended in C8) ---

    private const decimal Tolerance = 1e-15m;

    [Theory]
    [InlineData("2", 2, "1.4142135623730950488016887242")]
    [InlineData("1.5", 5, "1.0844717711976986137456099224")]
    [InlineData("0.01", 5, "0.3981071705534972507702523051")]
    [InlineData("0.5", 3, "0.7937005259840997373758528196")]
    [InlineData("1.0000001", 5, "1.0000000199999992000000480000")]
    [InlineData("400", 8, "2.1147425268811282390700740001")]
    [InlineData("3", 64, "1.0173139963058920767540383657")]
    public void NthRoot_MatchesKnownRoots(string x, int n, string expected) {
        decimal root = DecimalMath.NthRoot(decimal.Parse(x, CultureInfo.InvariantCulture), n);

        Assert.InRange(root - decimal.Parse(expected, CultureInfo.InvariantCulture), -Tolerance, Tolerance);
    }

    [Fact]
    public void NthRoot_OfTheGrowthFloorOverFiveYears_IsTheFloor() {
        decimal fiveYearFloor = 0.01m * 0.01m * 0.01m * 0.01m * 0.01m;

        Assert.InRange(DecimalMath.NthRoot(fiveYearFloor, 5) - 0.01m, -Tolerance, Tolerance);
    }

    [Fact]
    public void NthRoot_OfALargeIndex_DoesNotOverflow() {
        // 1e13 overflowed LLD 9's unreduced Newton (y^4 after the first step is about 1.6e49)
        decimal root = DecimalMath.NthRoot(10_000_000_000_000m, 5);

        Assert.InRange(root - 398.10717055349725077025230509m, -1e-12m, 1e-12m);
    }

    [Fact]
    public void NthRoot_NearTheDecimalMaximum_DoesNotOverflow() {
        decimal root = DecimalMath.NthRoot(79_000_000_000_000_000_000_000_000_000m, 2);

        Assert.InRange(root - 281_069_386_451_103.92029053149m, -1e-9m, 1e-9m);
    }

    [Fact]
    public void NthRoot_WithNOfOne_IsX() {
        Assert.Equal(1.2345m, DecimalMath.NthRoot(1.2345m, 1));
    }

    [Theory]
    [InlineData("1", 5, "1")]
    [InlineData("32", 5, "2")]
    [InlineData("0.03125", 5, "0.5")]
    [InlineData("1024", 10, "2")]
    public void NthRoot_OfExactPowers_IsTheBase(string x, int n, string expected) {
        decimal root = DecimalMath.NthRoot(decimal.Parse(x, CultureInfo.InvariantCulture), n);

        Assert.InRange(root - decimal.Parse(expected, CultureInfo.InvariantCulture), -1e-20m, 1e-20m);
    }

    [Fact]
    public void NthRoot_IsDeterministic() {
        Assert.Equal(DecimalMath.NthRoot(1.7m, 5), DecimalMath.NthRoot(1.7m, 5));
    }

    [Theory]
    [InlineData("0", 5)]
    [InlineData("-1", 5)]
    [InlineData("2", 0)]
    [InlineData("2", 65)]
    public void NthRoot_OutsideItsDomain_Throws(string x, int n) {
        Assert.Throws<ArgumentOutOfRangeException>(() => DecimalMath.NthRoot(decimal.Parse(x, CultureInfo.InvariantCulture), n));
    }

    [Fact]
    public void NthRoot_RaisedBackToN_ReturnsXAcrossMagnitudesAndDegrees() {
        decimal[] values = { 1e-10m, 0.0003m, 0.01m, 0.7m, 1m, 1.0000001m, 1.99m, 2m, 31.9m, 1_000m, 1e8m, 1e13m, 1e20m };
        int[] degrees = { 2, 3, 4, 5, 6, 7, 8, 12, 20, 64 };
        foreach (decimal x in values) {
            foreach (int n in degrees) {
                decimal root = DecimalMath.NthRoot(x, n);
                double relativeError = System.Math.Abs((double)root - System.Math.Pow((double)x, 1.0 / n)) / System.Math.Pow((double)x, 1.0 / n);
                Assert.True(relativeError < 1e-12, $"x = {x}, n = {n}: root {root}, relative error {relativeError}");
            }
        }
    }
}
