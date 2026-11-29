using System;
using InnoAndLogic.Scoring.Rules.Input;

namespace InnoAndLogic.Scoring.Data.Fx;

/// <summary>Every rate one scoring date needs, loaded once (LLD 10.2).</summary>
public interface IFxRateSnapshot {
    /// <summary>The month-end the rates are for: <c>MonthEnd.Target(scoringDate)</c>.</summary>
    DateOnly Target { get; }

    /// <summary>Units of <paramref name="to"/> per one unit of <paramref name="from"/>; null = no rate within the lag.</summary>
    FxConversion? Get(string from, string to);
}
