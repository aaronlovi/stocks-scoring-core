namespace InnoAndLogic.Scoring.Rules.Common;

/// <summary>A company's financial group, from each consumer's group map; <see cref="None"/> for an ordinary company.</summary>
public enum FinancialGroup {
    None,
    Bank,
    Lender,
    Insurer,
    Investment,
}
