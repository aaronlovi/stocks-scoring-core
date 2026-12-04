# stocks-scoring-core

Shared value-scoring rules for two stock screeners: EDGAR (US filers) and tsx-aggregator (TSX listings). One rule set, one implementation, shipped as NuGet packages from this repository's GitHub releases.

## Table of Contents

- [1. Packages](#1-packages)
- [2. Using the Packages](#2-using-the-packages)
  - [2.1. Using the Packages - Entry Points](#21-using-the-packages---entry-points)
  - [2.2. Using the Packages - Upgrading](#22-using-the-packages---upgrading)
- [3. Building](#3-building)
- [4. Conventions](#4-conventions)
- [5. FX Rates](#5-fx-rates)
- [6. License](#6-license)

## 1. Packages

| Package | Contents | Dependencies |
|---|---|---|
| `InnoAndLogic.Scoring.Rules` | Input contract, aggregation (stage 1) and evaluation (stage 2) of the scoring rules | None |
| `InnoAndLogic.Scoring.Data` | The shared `fx_rates` schema, its reader, fetchers and store | `InnoAndLogic.Scoring.Rules`, `InnoAndLogic.Persistence` |
| `InnoAndLogic.Scoring.TestCases` | Shared test cases (embedded JSON, synthetic figures only) and their loader | `InnoAndLogic.Scoring.Rules` |

The packages are published as assets of tagged GitHub releases (`vX.Y.Z`), not on nuget.org.

## 2. Using the Packages

### 2.1. Using the Packages - Entry Points

Scoring runs in two stages. A consumer's adapter maps its own data to a `CompanyInput`; the core does the rest.

| Step | Entry point | Package |
|---|---|---|
| Stage 1: figures from a company's statements, in its reporting currency | `Aggregator.Aggregate(CompanyInput, AggregationRules)` → `Result<CompanyFigures>` | Rules |
| Store and read the figures | `CompanyFiguresJson.Serialize` / `Deserialize`, or `CompanyFiguresJson.Converter` on a nested property | Rules |
| Stage 2: the scorecard at a price and the month-end FX rates | `Evaluator.Evaluate(CompanyFigures, MarketInput, EvaluationRules)` → `Result<ScoreResult>` | Rules |
| Store a scorecard compactly | `ScoreEncoding.Encode` / `Decode` (17 letters) | Rules |
| Name a check from its scorecard and number | `CheckCatalog.For(Scorecard, EvaluationRules)` | Rules |
| Rules an adapter needs while building its input | `Adapters.OpeningSheets`, `Adapters.NetIncomeToCommon`, `Adapters.EconomicEarningsGuards` | Rules |
| FX rates: schema, refresh and the rates for a scoring date | `SharedSchemaMigrations.Up`, `FxRateRefresher`, `FxRateReader.LoadForScoringDate` | Data |
| Check an adapter against the shared cases | `TestCaseLoader.LoadAll()`, `TestCaseRunner.Run` | TestCases |

Expected failures come back as a `Result` with an `ErrorCodes` value; adapters map the codes to their own.

### 2.2. Using the Packages - Upgrading

- Upgrade with the consumer's `scripts/update-scoring-core.sh vX.Y.Z`, then build and run the shared cases.
- **After a release that changes a rule, recompute the stored figures** (requeue or rebuild). Stored figures keep the rule they were computed with until then; the figures version changes only when their shape does, so nothing marks them as old.
- Measure the change on a copy of live data before deploying, and compare the live result with that measurement after the recompute.

## 3. Building

The SDK version is pinned in `global.json` (.NET 8).

```sh
dotnet restore
dotnet build -c Release
dotnet test -c Release
```

## 4. Conventions

- `net8.0`, nullable reference types on, implicit usings off, warnings treated as errors.
- No LINQ in production code; records instead of tuples; the Result pattern for expected failures.
- All amounts are `decimal`.
- xUnit, tests first. Test cases use synthetic figures only.

## 5. FX Rates

`InnoAndLogic.Scoring.Data` stores daily FX rates against the Canadian dollar in the shared `scoring_shared.fx_rates` table. **The rates are from the Bank of Canada** ([Valet API](https://www.bankofcanada.ca/valet/docs), [terms](https://www.bankofcanada.ca/terms/)); applications that show them name the Bank of Canada as their source. When the Bank of Canada has no rate for a currency, the European Central Bank's reference rate is used, through [Frankfurter](https://frankfurter.dev).

Each score uses the rates of the last month-end strictly before its scoring date.

## 6. License

MIT. See [LICENSE](LICENSE).
