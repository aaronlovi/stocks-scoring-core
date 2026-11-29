using System;
using InnoAndLogic.Scoring.Rules.Common;
using Xunit;

namespace InnoAndLogic.Scoring.Rules.Tests.Common;

public class ResultTests {
    [Fact]
    public void Success_HasNoErrorCodeAndAnEmptyMessage() {
        Assert.True(Result.Success.IsSuccess);
        Assert.False(Result.Success.IsFailure);
        Assert.Equal(ErrorCodes.None, Result.Success.ErrorCode);
        Assert.Equal("", Result.Success.ErrorMessage);
    }

    [Fact]
    public void Failure_CarriesItsCodeAndMessage() {
        Result result = Result.Failure(ErrorCodes.InvalidOptions, "WindowYears must be more than 0");

        Assert.True(result.IsFailure);
        Assert.False(result.IsSuccess);
        Assert.Equal(ErrorCodes.InvalidOptions, result.ErrorCode);
        Assert.Equal("WindowYears must be more than 0", result.ErrorMessage);
    }

    [Fact]
    public void Failure_WithErrorCodeNone_Throws() {
        Assert.Throws<ArgumentOutOfRangeException>(() => Result.Failure(ErrorCodes.None, "not a failure"));
    }

    [Fact]
    public void GenericSuccess_CarriesItsValue() {
        Result<decimal> result = Result<decimal>.Success(1.25m);

        Assert.True(result.IsSuccess);
        Assert.Equal(ErrorCodes.None, result.ErrorCode);
        Assert.Equal("", result.ErrorMessage);
        Assert.Equal(1.25m, result.Value);
    }

    [Fact]
    public void GenericSuccess_AllowsANullValue() {
        Result<string?> result = Result<string?>.Success(null);

        Assert.True(result.IsSuccess);
        Assert.Null(result.Value);
    }

    [Fact]
    public void GenericFailure_CarriesItsCodeAndMessageAndNoValue() {
        Result<string> result = Result<string>.Failure(ErrorCodes.FxUnavailable, "no USD rate");

        Assert.True(result.IsFailure);
        Assert.Equal(ErrorCodes.FxUnavailable, result.ErrorCode);
        Assert.Equal("no USD rate", result.ErrorMessage);
        Assert.Null(result.Value);
    }

    [Fact]
    public void GenericFailure_WithErrorCodeNone_Throws() {
        Assert.Throws<ArgumentOutOfRangeException>(() => Result<int>.Failure(ErrorCodes.None, "not a failure"));
    }
}
