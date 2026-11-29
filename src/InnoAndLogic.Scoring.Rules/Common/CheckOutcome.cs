using System.Text.Json.Serialization;

namespace InnoAndLogic.Scoring.Rules.Common;

/// <summary>The outcome of one scoring check.</summary>
/// <remarks>Serialized by name, so stored figures and results survive a reordering of the members.</remarks>
[JsonConverter(typeof(JsonStringEnumConverter))]
public enum CheckOutcome {
    /// <summary>The company meets the check.</summary>
    Pass,

    /// <summary>The company fails the check, including a sign rule failure such as negative equity.</summary>
    Fail,

    /// <summary>A figure the check needs is missing, so the check can't be judged.</summary>
    NotAvailable,
}
