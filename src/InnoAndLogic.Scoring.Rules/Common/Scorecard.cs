using System.Text.Json.Serialization;

namespace InnoAndLogic.Scoring.Rules.Common;

/// <summary>The set of checks a company is scored on: the ordinary checks, or one financial group's.</summary>
/// <remarks>Serialized by name, so stored figures and results survive a reordering of the members.</remarks>
[JsonConverter(typeof(JsonStringEnumConverter))]
public enum Scorecard {
    /// <summary>The ordinary checks 1–16, for a company outside the financial groups.</summary>
    Ordinary,

    /// <summary>The financial checks F-1..F-16 with the bank thresholds.</summary>
    Bank,

    /// <summary>The financial checks F-1..F-16 with the lender thresholds.</summary>
    Lender,

    /// <summary>The financial checks F-1..F-16 with the insurer thresholds.</summary>
    Insurer,

    /// <summary>The financial checks F-1..F-16 with the investment-company thresholds.</summary>
    Investment,
}
