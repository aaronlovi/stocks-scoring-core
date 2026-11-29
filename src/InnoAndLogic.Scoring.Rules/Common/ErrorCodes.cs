namespace InnoAndLogic.Scoring.Rules.Common;

/// <summary>Expected failures of the scoring packages. Adapters map them to their own codes, so the numbers are fixed.</summary>
public enum ErrorCodes {
    None = 0,
    InvalidInput = 1,
    UnknownFiguresVersion = 2,
    InvalidOptions = 3,
    FxUnavailable = 4,
    FetchFailed = 5,
}
