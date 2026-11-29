using InnoAndLogic.Scoring.Rules.Common;
using Xunit;

namespace InnoAndLogic.Scoring.Rules.Tests.Common;

/// <summary>Consumers map these codes to their own, so their numbers are part of the contract (LLD 3).</summary>
public class ErrorCodesTests {
    [Theory]
    [InlineData(ErrorCodes.None, 0)]
    [InlineData(ErrorCodes.InvalidInput, 1)]
    [InlineData(ErrorCodes.UnknownFiguresVersion, 2)]
    [InlineData(ErrorCodes.InvalidOptions, 3)]
    [InlineData(ErrorCodes.FxUnavailable, 4)]
    [InlineData(ErrorCodes.FetchFailed, 5)]
    [InlineData(ErrorCodes.UnreadableFigures, 6)]
    public void ErrorCodes_KeepTheirNumbers(ErrorCodes code, int expectedNumber) {
        Assert.Equal(expectedNumber, (int)code);
    }
}
