using System.Text.Json.Serialization;

namespace InnoAndLogic.Scoring.Rules.Common;

/// <summary>A company's financial group, from each consumer's group map; it picks the scorecard.</summary>
/// <remarks>Serialized by name, so stored figures and results survive a reordering of the members.</remarks>
[JsonConverter(typeof(JsonStringEnumConverter))]
public enum FinancialGroup {
    /// <summary>Not a financial company: scored on the ordinary scorecard.</summary>
    None,

    /// <summary>A bank.</summary>
    Bank,

    /// <summary>A lender other than a bank, such as a credit agency or a card lender.</summary>
    Lender,

    /// <summary>An insurer.</summary>
    Insurer,

    /// <summary>An investment company, such as a fund or a commodity pool (asset managers stay ordinary).</summary>
    Investment,
}
