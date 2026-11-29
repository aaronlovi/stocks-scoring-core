using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using InnoAndLogic.Scoring.Rules.Common;

namespace InnoAndLogic.Scoring.Data.Fx;

/// <summary>A source of published FX rates against CAD (LLD 10.3).</summary>
public interface IFxRateFetcher {
    /// <summary>The source's id, as stored in <c>fx_rates.source</c>.</summary>
    string Source { get; }

    /// <summary>
    /// The rates published for <paramref name="currencies"/> (each ≠ CAD) between <paramref name="start"/> and
    /// <paramref name="end"/>, inclusive. A day without a rate is simply absent. A request or format error is
    /// <see cref="ErrorCodes.FetchFailed"/>; invalid arguments are <see cref="ErrorCodes.InvalidInput"/>, before any request.
    /// </summary>
    Task<Result<IReadOnlyList<FxRateRow>>> Fetch(IReadOnlyList<string> currencies, DateOnly start, DateOnly end, CancellationToken ct);
}
