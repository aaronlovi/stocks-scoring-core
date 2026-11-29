namespace InnoAndLogic.Scoring.Data.Fx;

/// <summary>The FX rate sources, as stored in <c>fx_rates.source</c>, and the pivot currency they quote against.</summary>
public static class FxSources {
    /// <summary>The Bank of Canada's Valet API: X → CAD rows; attribution required.</summary>
    public const string BankOfCanada = "boc";

    /// <summary>The ECB's rates through Frankfurter v2: CAD → X rows; the fallback.</summary>
    public const string Frankfurter = "frankfurter-ecb";

    /// <summary>Every stored rate is against the Canadian dollar, in one direction or the other.</summary>
    public const string PivotCurrency = "CAD";
}
