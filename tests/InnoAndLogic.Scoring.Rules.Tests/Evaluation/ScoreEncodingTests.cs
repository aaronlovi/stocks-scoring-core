using System.Collections.Generic;
using InnoAndLogic.Scoring.Rules.Common;
using InnoAndLogic.Scoring.Rules.Evaluation;
using Xunit;

namespace InnoAndLogic.Scoring.Rules.Tests.Evaluation;

public class ScoreEncodingTests {
    private static List<CheckOutcome> Outcomes(string letters) {
        List<CheckOutcome> outcomes = new();
        foreach (char letter in letters)
            outcomes.Add(letter == 'P' ? CheckOutcome.Pass : letter == 'F' ? CheckOutcome.Fail : CheckOutcome.NotAvailable);
        return outcomes;
    }

    [Theory]
    [InlineData(Scorecard.Ordinary, "OPPPPPPPPPPPPPPPP")]
    [InlineData(Scorecard.Bank, "BPFNPFNPFNPFNPFNP")]
    [InlineData(Scorecard.Lender, "LFFFFFFFFFFFFFFFF")]
    [InlineData(Scorecard.Insurer, "INNNNNNNNNNNNNNNN")]
    [InlineData(Scorecard.Investment, "VPPPPPPPPPPPPPPPF")]
    public void EncodeAndDecode_RoundTrip(Scorecard scorecard, string encoded) {
        string encodedAgain = ScoreEncoding.Encode(scorecard, Outcomes(encoded.Substring(1)));
        Result<DecodedScore> decoded = ScoreEncoding.Decode(encoded);

        Assert.Equal(encoded, encodedAgain);
        Assert.True(decoded.IsSuccess);
        Assert.Equal(scorecard, decoded.Value!.Scorecard);
        Assert.False(decoded.Value.IsLegacy);
        Assert.Equal(Outcomes(encoded.Substring(1)), decoded.Value.Outcomes);
    }

    [Fact]
    public void Decode_AcceptsALegacyFifteenLetterString() {
        Result<DecodedScore> decoded = ScoreEncoding.Decode("PPPFFFNNNPPPFFF");

        Assert.True(decoded.IsSuccess);
        Assert.Equal(Scorecard.Ordinary, decoded.Value!.Scorecard);
        Assert.True(decoded.Value.IsLegacy);
        Assert.Equal(15, decoded.Value.Outcomes.Count);
        Assert.Equal(CheckOutcome.NotAvailable, decoded.Value.Outcomes[6]);
    }

    [Theory]
    [InlineData("")]
    [InlineData("OPPPP")]
    [InlineData("XPPPPPPPPPPPPPPPP")]
    [InlineData("OPPPPPPPPPPPPPPPX")]
    [InlineData("oPPPPPPPPPPPPPPPP")]
    [InlineData("PPPPPPPPPPPPPPPP")]
    [InlineData("PPPPPPPPPPPPPPX")]
    [InlineData(null)]
    public void Decode_WithAnythingElse_FailsWithInvalidInput(string? encoded) {
        Result<DecodedScore> decoded = ScoreEncoding.Decode(encoded);

        Assert.Equal(ErrorCodes.InvalidInput, decoded.ErrorCode);
    }

    [Fact]
    public void Encode_WithoutSixteenOutcomes_Throws() {
        Assert.Throws<System.ArgumentException>(() => ScoreEncoding.Encode(Scorecard.Ordinary, Outcomes("PPP")));
    }
}
