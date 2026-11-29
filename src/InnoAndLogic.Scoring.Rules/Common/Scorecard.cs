namespace InnoAndLogic.Scoring.Rules.Common;

/// <summary>The set of checks a company is scored on: the ordinary checks, or one financial group's.</summary>
public enum Scorecard {
    Ordinary,
    Bank,
    Lender,
    Insurer,
    Investment,
}
