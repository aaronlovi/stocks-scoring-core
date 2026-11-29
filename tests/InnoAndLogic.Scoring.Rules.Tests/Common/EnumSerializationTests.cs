using System.Text.Json;
using InnoAndLogic.Scoring.Rules.Common;
using Xunit;

namespace InnoAndLogic.Scoring.Rules.Tests.Common;

/// <summary>The enums stored in figures and results serialize by name, whatever the caller's options.</summary>
public class EnumSerializationTests {
    [Fact]
    public void FinancialGroup_SerializesByName() {
        Assert.Equal("\"Investment\"", JsonSerializer.Serialize(FinancialGroup.Investment));
        Assert.Equal(FinancialGroup.Lender, JsonSerializer.Deserialize<FinancialGroup>("\"Lender\""));
    }

    [Fact]
    public void Scorecard_SerializesByName() {
        Assert.Equal("\"Insurer\"", JsonSerializer.Serialize(Scorecard.Insurer));
        Assert.Equal(Scorecard.Ordinary, JsonSerializer.Deserialize<Scorecard>("\"Ordinary\""));
    }

    [Fact]
    public void CheckOutcome_SerializesByName() {
        Assert.Equal("\"NotAvailable\"", JsonSerializer.Serialize(CheckOutcome.NotAvailable));
        Assert.Equal(CheckOutcome.Fail, JsonSerializer.Deserialize<CheckOutcome>("\"Fail\""));
    }
}
