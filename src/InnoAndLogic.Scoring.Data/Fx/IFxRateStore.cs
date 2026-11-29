using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using InnoAndLogic.Scoring.Rules.Common;

namespace InnoAndLogic.Scoring.Data.Fx;

/// <summary>Stores fetched rates in <c>scoring_shared.fx_rates</c> (LLD 10.3).</summary>
public interface IFxRateStore {
    /// <summary>Inserts the rows not stored yet; a stored rate is never restated. Returns the number of rows inserted.</summary>
    Task<Result<int>> Upsert(IReadOnlyList<FxRateRow> rows, CancellationToken ct);
}
