using System;
using System.Collections.Generic;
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
}
