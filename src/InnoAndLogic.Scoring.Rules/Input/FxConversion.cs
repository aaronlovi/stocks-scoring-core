using System;

namespace InnoAndLogic.Scoring.Rules.Input;

/// <summary>One FX rate used to convert into the price currency.</summary>
/// <param name="Rate">Price-currency units per one unit of the other currency.</param>
/// <param name="RateDate">The date the rate was published for (for a cross rate, the older leg's).</param>
/// <param name="Source">Where the rate came from (<c>boc</c>, <c>frankfurter-ecb</c>, or both legs' sources joined).</param>
public sealed record FxConversion(decimal Rate, DateOnly RateDate, string Source);
