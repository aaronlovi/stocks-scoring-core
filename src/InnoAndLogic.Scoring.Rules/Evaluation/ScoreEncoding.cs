using System;
using System.Collections.Generic;
using InnoAndLogic.Scoring.Rules.Common;

namespace InnoAndLogic.Scoring.Rules.Evaluation;

/// <summary>A decoded check string.</summary>
/// <param name="Scorecard">The scorecard; <see cref="Scorecard.Ordinary"/> for a legacy string.</param>
/// <param name="Outcomes">The checks' outcomes in order: 16, or 15 for a legacy string.</param>
/// <param name="IsLegacy">True for EDGAR's 15-letter strings from before version 1.</param>
public sealed record DecodedScore(Scorecard Scorecard, IReadOnlyList<CheckOutcome> Outcomes, bool IsLegacy);

/// <summary>
/// The stored check string (LLD 7.5): a scorecard letter (O, B, L, I, V) and 16 letters P, F or N, 17 characters.
/// Decode also reads EDGAR's legacy 15-letter strings.
/// </summary>
public static class ScoreEncoding {
    /// <summary>The number of checks on every scorecard.</summary>
    public const int CheckCount = 16;

    /// <summary>The number of checks in EDGAR's strings from before version 1.</summary>
    public const int LegacyCheckCount = 15;

    /// <summary>The 17-letter string of <paramref name="score"/>'s scorecard and checks.</summary>
    public static string Encode(ScoreResult score) {
        ArgumentNullException.ThrowIfNull(score);
        List<CheckOutcome> outcomes = new(score.Checks.Count);
        foreach (CheckResult check in score.Checks)
            outcomes.Add(check.Outcome);
        return Encode(score.Scorecard, outcomes);
    }

    /// <summary>The 17-letter string of a scorecard and its 16 outcomes; throws for any other count.</summary>
    public static string Encode(Scorecard scorecard, IReadOnlyList<CheckOutcome> outcomes) {
        if (outcomes.Count != CheckCount)
            throw new ArgumentException($"A score has {CheckCount} checks, not {outcomes.Count}.", nameof(outcomes));
        char[] letters = new char[CheckCount + 1];
        letters[0] = ScorecardLetter(scorecard);
        for (int i = 0; i < CheckCount; i++)
            letters[i + 1] = OutcomeLetter(outcomes[i]);
        return new string(letters);
    }

    /// <summary>A 17-letter string, or EDGAR's legacy 15 letters as ordinary; anything else is <see cref="ErrorCodes.InvalidInput"/>.</summary>
    public static Result<DecodedScore> Decode(string? encoded) {
        if (encoded is null)
            return Invalid("null");
        if (encoded.Length == LegacyCheckCount) {
            Result<List<CheckOutcome>> legacy = DecodeOutcomes(encoded, 0);
            return legacy.IsSuccess
                ? Result<DecodedScore>.Success(new DecodedScore(Scorecard.Ordinary, legacy.Value!, IsLegacy: true))
                : Invalid(encoded);
        }
        if (encoded.Length != CheckCount + 1 || !TryScorecard(encoded[0], out Scorecard scorecard))
            return Invalid(encoded);
        Result<List<CheckOutcome>> outcomes = DecodeOutcomes(encoded, 1);
        return outcomes.IsSuccess
            ? Result<DecodedScore>.Success(new DecodedScore(scorecard, outcomes.Value!, IsLegacy: false))
            : Invalid(encoded);
    }

    private static Result<List<CheckOutcome>> DecodeOutcomes(string encoded, int start) {
        List<CheckOutcome> outcomes = new(encoded.Length - start);
        for (int i = start; i < encoded.Length; i++) {
            switch (encoded[i]) {
                case 'P': outcomes.Add(CheckOutcome.Pass); break;
                case 'F': outcomes.Add(CheckOutcome.Fail); break;
                case 'N': outcomes.Add(CheckOutcome.NotAvailable); break;
                default: return Result<List<CheckOutcome>>.Failure(ErrorCodes.InvalidInput, "not a check letter");
            }
        }
        return Result<List<CheckOutcome>>.Success(outcomes);
    }

    private static char ScorecardLetter(Scorecard scorecard) => scorecard switch {
        Scorecard.Ordinary => 'O',
        Scorecard.Bank => 'B',
        Scorecard.Lender => 'L',
        Scorecard.Insurer => 'I',
        Scorecard.Investment => 'V',
        _ => throw new ArgumentOutOfRangeException(nameof(scorecard), scorecard, "Unknown scorecard."),
    };

    private static bool TryScorecard(char letter, out Scorecard scorecard) {
        switch (letter) {
            case 'O': scorecard = Scorecard.Ordinary; return true;
            case 'B': scorecard = Scorecard.Bank; return true;
            case 'L': scorecard = Scorecard.Lender; return true;
            case 'I': scorecard = Scorecard.Insurer; return true;
            case 'V': scorecard = Scorecard.Investment; return true;
            default: scorecard = Scorecard.Ordinary; return false;
        }
    }

    private static char OutcomeLetter(CheckOutcome outcome) => outcome switch {
        CheckOutcome.Pass => 'P',
        CheckOutcome.Fail => 'F',
        CheckOutcome.NotAvailable => 'N',
        _ => throw new ArgumentOutOfRangeException(nameof(outcome), outcome, "Unknown outcome."),
    };

    private static Result<DecodedScore> Invalid(string encoded) =>
        Result<DecodedScore>.Failure(ErrorCodes.InvalidInput, $"'{encoded}' is not a 17-letter or legacy 15-letter check string");
}
