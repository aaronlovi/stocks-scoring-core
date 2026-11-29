using InnoAndLogic.Scoring.Rules.Common;
using Xunit;

namespace InnoAndLogic.Scoring.Rules.Tests.Common;

public class CurrencyCodeTests {
    [Theory]
    [InlineData("CAD")]
    [InlineData("USD")]
    [InlineData("AAA")]
    [InlineData("ZZZ")]
    public void IsValid_WithThreeUpperCaseLetters_ReturnsTrue(string code) {
        Assert.True(CurrencyCode.IsValid(code));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("US")]
    [InlineData("USDX")]
    [InlineData("usd")]
    [InlineData("Usd")]
    [InlineData("U5D")]
    [InlineData("U D")]
    [InlineData("ÉUR")]
    [InlineData("ＵＳＤ")]
    public void IsValid_WithAnythingElse_ReturnsFalse(string? code) {
        Assert.False(CurrencyCode.IsValid(code));
    }
}
