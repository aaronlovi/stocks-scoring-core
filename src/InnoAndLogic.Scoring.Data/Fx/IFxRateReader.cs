using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using InnoAndLogic.Scoring.Rules.Common;
using InnoAndLogic.Scoring.Rules.Input;

namespace InnoAndLogic.Scoring.Data.Fx;

/// <summary>Reads the scoring rates from <c>scoring_shared.fx_rates</c> (LLD 10.2).</summary>
public interface IFxRateReader {
    /// <summary>Units of <paramref name="to"/> per one unit of <paramref name="from"/> at the latest month-end strictly before <paramref name="scoringDate"/> (W-7); null = no rate within the lag.</summary>
    Task<Result<FxConversion?>> GetScoringRate(string from, string to, DateOnly scoringDate, CancellationToken ct);

    /// <summary>Every pair among <paramref name="currencies"/> for one scoring date, in one read, for a batch.</summary>
    Task<Result<IFxRateSnapshot>> LoadForScoringDate(IReadOnlyList<string> currencies, DateOnly scoringDate, CancellationToken ct);
}
