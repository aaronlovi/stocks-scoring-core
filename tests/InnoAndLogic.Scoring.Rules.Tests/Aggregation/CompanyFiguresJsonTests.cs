using System.Text.Json;
using InnoAndLogic.Scoring.Rules.Aggregation;
using InnoAndLogic.Scoring.Rules.Common;
using InnoAndLogic.Scoring.Rules.Options;
using Xunit;
using static InnoAndLogic.Scoring.Rules.Tests.Support.TestInputs;

namespace InnoAndLogic.Scoring.Rules.Tests.Aggregation;

public class CompanyFiguresJsonTests {
    private static CompanyFigures OrdinaryFigures() =>
        Aggregator.Aggregate(Company("2025-12-31", "2024-12-31", "2023-12-31", "2022-12-31", "2021-12-31"), new AggregationRules()).Value!;

    private static CompanyFigures BankFigures() =>
        Aggregator.Aggregate(Bank("2025-12-31", "2024-12-31", "2023-12-31", "2022-12-31", "2021-12-31"), new AggregationRules()).Value!;

    [Fact]
    public void Serialize_WritesWhatTheDefaultOptionsWrite_SoStoredTextDoesNotChange() {
        CompanyFigures figures = BankFigures();

        Assert.Equal(JsonSerializer.Serialize(figures), CompanyFiguresJson.Serialize(figures));
    }

    [Fact]
    public void Deserialize_ReadsBackWhatSerializeWrote() {
        CompanyFigures figures = BankFigures();

        Result<CompanyFigures> read = CompanyFiguresJson.Deserialize(CompanyFiguresJson.Serialize(figures));

        Assert.True(read.IsSuccess);
        Assert.Equal(CompanyFiguresJson.Serialize(figures), CompanyFiguresJson.Serialize(read.Value!));
    }

    [Fact]
    public void Deserialize_ReadsCamelCaseToo() {
        CompanyFigures figures = OrdinaryFigures();
        string camelCase = JsonSerializer.Serialize(figures, new JsonSerializerOptions(JsonSerializerDefaults.Web));

        Result<CompanyFigures> read = CompanyFiguresJson.Deserialize(camelCase);

        Assert.True(read.IsSuccess);
        Assert.Equal(CompanyFiguresJson.Serialize(figures), CompanyFiguresJson.Serialize(read.Value!));
    }

    [Fact]
    public void Deserialize_WithAnotherVersion_IsUnknownFiguresVersion() {
        string json = CompanyFiguresJson.Serialize(OrdinaryFigures() with { Version = CompanyFigures.CurrentVersion + 1 });

        Result<CompanyFigures> read = CompanyFiguresJson.Deserialize(json);

        Assert.Equal(ErrorCodes.UnknownFiguresVersion, read.ErrorCode);
    }

    [Theory]
    [InlineData("")]
    [InlineData("not json")]
    [InlineData("null")]
    [InlineData("[1, 2]")]
    [InlineData("{\"Version\": \"one\"}")]
    public void Deserialize_WithUnreadableText_IsUnreadableFigures(string json) {
        Assert.Equal(ErrorCodes.UnreadableFigures, CompanyFiguresJson.Deserialize(json).ErrorCode);
    }

    [Fact]
    public void Deserialize_WithNull_Throws() {
        Assert.Throws<System.ArgumentNullException>(() => CompanyFiguresJson.Deserialize(null!));
    }

    [Fact]
    public void Deserialize_IgnoresAFieldItDoesNotKnow() {
        string json = CompanyFiguresJson.Serialize(OrdinaryFigures()).Replace("{\"Version\"", "{\"Later\":1,\"Version\"");

        Assert.True(CompanyFiguresJson.Deserialize(json).IsSuccess);
    }

    [Fact]
    public void SerializeFinancial_RoundTrips() {
        FinancialFigures financial = BankFigures().Financial!;

        string json = CompanyFiguresJson.SerializeFinancial(financial);
        Result<FinancialFigures> read = CompanyFiguresJson.DeserializeFinancial(json);

        Assert.Equal(JsonSerializer.Serialize(financial), json);
        Assert.True(read.IsSuccess);
        Assert.Equal(json, CompanyFiguresJson.SerializeFinancial(read.Value!));
    }

    [Theory]
    [InlineData("null")]
    [InlineData("{")]
    public void DeserializeFinancial_WithUnreadableText_IsUnreadableFigures(string json) {
        Assert.Equal(ErrorCodes.UnreadableFigures, CompanyFiguresJson.DeserializeFinancial(json).ErrorCode);
    }

    private sealed record Holder(string Name, [property: System.Text.Json.Serialization.JsonConverter(typeof(CompanyFiguresJson.Converter))] CompanyFigures? Figures);

    [Fact]
    public void Converter_OnANestedProperty_WritesTheFixedFormEvenUnderTheCallersOptions() {
        CompanyFigures figures = BankFigures();
        JsonSerializerOptions callerOptions = new(JsonSerializerDefaults.Web);

        string json = JsonSerializer.Serialize(new Holder("x", figures), callerOptions);

        using JsonDocument document = JsonDocument.Parse(json);
        Assert.Equal(CompanyFiguresJson.Serialize(figures), document.RootElement.GetProperty("figures").GetRawText());
    }

    [Fact]
    public void Converter_ReadsTheNestedPropertyBack() {
        CompanyFigures figures = BankFigures();
        JsonSerializerOptions callerOptions = new(JsonSerializerDefaults.Web);

        Holder read = JsonSerializer.Deserialize<Holder>(JsonSerializer.Serialize(new Holder("x", figures), callerOptions), callerOptions)!;

        Assert.Equal(CompanyFiguresJson.Serialize(figures), CompanyFiguresJson.Serialize(read.Figures!));
    }

    [Fact]
    public void Converter_WritesAndReadsANullProperty() {
        string json = JsonSerializer.Serialize(new Holder("x", null));

        Assert.Contains("\"Figures\":null", json);
        Assert.Null(JsonSerializer.Deserialize<Holder>(json)!.Figures);
    }

    [Fact]
    public void Deserialize_FromAnElement_ChecksTheVersion() {
        string json = CompanyFiguresJson.Serialize(OrdinaryFigures() with { Version = CompanyFigures.CurrentVersion + 1 });
        using JsonDocument document = JsonDocument.Parse(json);

        Assert.Equal(ErrorCodes.UnknownFiguresVersion, CompanyFiguresJson.Deserialize(document.RootElement).ErrorCode);
    }

    [Fact]
    public void Deserialize_FromAnElement_ReadsTheFigures() {
        CompanyFigures figures = OrdinaryFigures();
        using JsonDocument document = JsonDocument.Parse(CompanyFiguresJson.Serialize(figures));

        Result<CompanyFigures> read = CompanyFiguresJson.Deserialize(document.RootElement);

        Assert.True(read.IsSuccess);
        Assert.Equal(CompanyFiguresJson.Serialize(figures), CompanyFiguresJson.Serialize(read.Value!));
    }

    [Theory]
    [InlineData("null")]
    [InlineData("42")]
    [InlineData("{\"Version\": \"one\"}")]
    public void Deserialize_FromAnUnreadableElement_IsUnreadableFigures(string json) {
        using JsonDocument document = JsonDocument.Parse(json);

        Assert.Equal(ErrorCodes.UnreadableFigures, CompanyFiguresJson.Deserialize(document.RootElement).ErrorCode);
    }
}
