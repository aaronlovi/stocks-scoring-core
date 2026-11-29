using InnoAndLogic.Scoring.Rules.Common;

namespace InnoAndLogic.Scoring.Rules.Options;

/// <summary>Settings for stage 1 (Aggregate). Consumers bind them from configuration and pass them in.</summary>
public sealed record AggregationRules {
    /// <summary>W-1: the number of annual years in the window.</summary>
    public int WindowYears { get; init; } = 5;

    /// <summary>W-3: an opening balance sheet is at least this many days before the year end.</summary>
    public int OpeningMinDays { get; init; } = 330;

    /// <summary>W-3: an opening balance sheet is at most this many days before the year end.</summary>
    public int OpeningMaxDays { get; init; } = 400;

    /// <summary>W-5: the newest year counts as the latest year only when it is at most this many days old.</summary>
    public int LatestYearMaxAgeDays { get; init; } = 460;

    /// <summary>W-10: the minimum number of years for the ordinary ROE.</summary>
    public int MinRoeYears { get; init; } = 2;

    /// <summary>W-10: the minimum number of years for the financial (V5) averages and ROE.</summary>
    public int MinFinancialYears { get; init; } = 3;

    /// <summary>Every setting &gt; 0 and the opening window non-empty; else <see cref="ErrorCodes.InvalidOptions"/> naming the setting.</summary>
    public Result Validate() {
        if (WindowYears <= 0)
            return MustBePositive(nameof(WindowYears), WindowYears);
        if (OpeningMinDays <= 0)
            return MustBePositive(nameof(OpeningMinDays), OpeningMinDays);
        if (OpeningMaxDays <= 0)
            return MustBePositive(nameof(OpeningMaxDays), OpeningMaxDays);
        if (LatestYearMaxAgeDays <= 0)
            return MustBePositive(nameof(LatestYearMaxAgeDays), LatestYearMaxAgeDays);
        if (MinRoeYears <= 0)
            return MustBePositive(nameof(MinRoeYears), MinRoeYears);
        if (MinFinancialYears <= 0)
            return MustBePositive(nameof(MinFinancialYears), MinFinancialYears);
        if (OpeningMinDays >= OpeningMaxDays)
            return Result.Failure(ErrorCodes.InvalidOptions,
                $"{nameof(OpeningMinDays)} ({OpeningMinDays}) must be less than {nameof(OpeningMaxDays)} ({OpeningMaxDays})");
        return Result.Success;
    }

    private static Result MustBePositive(string name, int value) =>
        Result.Failure(ErrorCodes.InvalidOptions, $"{name} ({value}) must be more than 0");
}
