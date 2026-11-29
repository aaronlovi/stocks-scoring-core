namespace InnoAndLogic.Scoring.Rules.Common;

/// <summary>Expected failures of the scoring packages. Adapters map them to their own codes, so the numbers are fixed.</summary>
public enum ErrorCodes {
    /// <summary>No error: the operation succeeded.</summary>
    None = 0,

    /// <summary>The company input breaks the input contract; the adapter logs and skips the company.</summary>
    InvalidInput = 1,

    /// <summary>Stored figures carry a version this package can't read; the consumer shows the company as rebuilding.</summary>
    UnknownFiguresVersion = 2,

    /// <summary>A rules setting is out of range; the consumer fails at start-up.</summary>
    InvalidOptions = 3,

    /// <summary>No FX rate could be read for a needed currency pair.</summary>
    FxUnavailable = 4,

    /// <summary>A request to an FX rate source failed.</summary>
    FetchFailed = 5,

    /// <summary>Stored figures aren't readable JSON of the expected shape; the consumer shows the company as rebuilding.</summary>
    UnreadableFigures = 6,
}
