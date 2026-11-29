using System;

namespace InnoAndLogic.Scoring.Rules.Common;

/// <summary>
/// The outcome of an operation that can fail in an expected way. The same shape as EDGAR's and InnoAndLogic's
/// Result, kept local so the rules package has no dependencies.
/// </summary>
/// <param name="ErrorCode">The failure code, or <see cref="ErrorCodes.None"/> on success.</param>
/// <param name="ErrorMessage">What went wrong, for logs; empty on success.</param>
public record Result(ErrorCodes ErrorCode, string ErrorMessage) {
    public static readonly Result Success = new(ErrorCodes.None, "");

    public bool IsSuccess => ErrorCode == ErrorCodes.None;
    public bool IsFailure => !IsSuccess;

    public static Result Failure(ErrorCodes code, string message) => new(ResultGuard.RequireFailureCode(code), message);
}

/// <summary>The outcome of an operation that returns a value on success. The value may itself be null on success.</summary>
/// <param name="ErrorCode">The failure code, or <see cref="ErrorCodes.None"/> on success.</param>
/// <param name="ErrorMessage">What went wrong, for logs; empty on success.</param>
/// <param name="Value">The result on success; the default value on failure.</param>
public record Result<T>(ErrorCodes ErrorCode, string ErrorMessage, T? Value) {
    public bool IsSuccess => ErrorCode == ErrorCodes.None;
    public bool IsFailure => !IsSuccess;

    public static Result<T> Success(T value) => new(ErrorCodes.None, "", value);
    public static Result<T> Failure(ErrorCodes code, string message) => new(ResultGuard.RequireFailureCode(code), message, default);
}

internal static class ResultGuard {
    /// <summary>A failure must carry a failure code; <see cref="ErrorCodes.None"/> would read as success.</summary>
    internal static ErrorCodes RequireFailureCode(ErrorCodes code) =>
        code == ErrorCodes.None
            ? throw new ArgumentOutOfRangeException(nameof(code), code, "A failure needs an error code other than None.")
            : code;
}
