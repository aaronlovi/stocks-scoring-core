using System;

namespace InnoAndLogic.Scoring.Rules.Common;

/// <summary>
/// The outcome of an operation that can fail in an expected way. The same shape as EDGAR's and InnoAndLogic's
/// Result, kept local so the rules package has no dependencies.
/// </summary>
/// <param name="ErrorCode">The failure code, or <see cref="ErrorCodes.None"/> on success.</param>
/// <param name="ErrorMessage">What went wrong, for logs; empty on success.</param>
public record Result(ErrorCodes ErrorCode, string ErrorMessage) {
    /// <summary>The one success value.</summary>
    public static readonly Result Success = new(ErrorCodes.None, "");

    /// <summary>True when there is no error.</summary>
    public bool IsSuccess => ErrorCode == ErrorCodes.None;

    /// <summary>True when there is an error.</summary>
    public bool IsFailure => !IsSuccess;

    /// <summary>A failure with <paramref name="code"/>, which must not be <see cref="ErrorCodes.None"/>, and a message for logs.</summary>
    public static Result Failure(ErrorCodes code, string message) => new(ResultGuard.RequireFailureCode(code), message);
}

/// <summary>The outcome of an operation that returns a value on success. The value may itself be null on success.</summary>
/// <param name="ErrorCode">The failure code, or <see cref="ErrorCodes.None"/> on success.</param>
/// <param name="ErrorMessage">What went wrong, for logs; empty on success.</param>
/// <param name="Value">The result on success; the default value on failure.</param>
public record Result<T>(ErrorCodes ErrorCode, string ErrorMessage, T? Value) {
    /// <summary>True when there is no error.</summary>
    public bool IsSuccess => ErrorCode == ErrorCodes.None;

    /// <summary>True when there is an error.</summary>
    public bool IsFailure => !IsSuccess;

    /// <summary>A success carrying <paramref name="value"/>, which may be null.</summary>
    public static Result<T> Success(T value) => new(ErrorCodes.None, "", value);

    /// <summary>A failure with <paramref name="code"/>, which must not be <see cref="ErrorCodes.None"/>, and a message; no value.</summary>
    public static Result<T> Failure(ErrorCodes code, string message) => new(ResultGuard.RequireFailureCode(code), message, default);
}

internal static class ResultGuard {
    /// <summary>A failure must carry a failure code; <see cref="ErrorCodes.None"/> would read as success.</summary>
    internal static ErrorCodes RequireFailureCode(ErrorCodes code) =>
        code == ErrorCodes.None
            ? throw new ArgumentOutOfRangeException(nameof(code), code, "A failure needs an error code other than None.")
            : code;
}
