# stocks-scoring-core

Shared value-scoring rules for two stock screeners: EDGAR (US filers) and tsx-aggregator (TSX listings). One rule set, one implementation, shipped as NuGet packages from this repository's GitHub releases.

## Table of Contents

- [1. Packages](#1-packages)
- [2. Building](#2-building)
- [3. Conventions](#3-conventions)
- [4. FX Rates](#4-fx-rates)
- [5. License](#5-license)

## 1. Packages

| Package | Contents | Dependencies |
|---|---|---|
| `InnoAndLogic.Scoring.Rules` | Input contract, aggregation (stage 1) and evaluation (stage 2) of the scoring rules | None |
| `InnoAndLogic.Scoring.Data` | The shared `fx_rates` schema, its reader, fetchers and store | `InnoAndLogic.Scoring.Rules`, `InnoAndLogic.Persistence` |
| `InnoAndLogic.Scoring.TestCases` | Shared test cases (embedded JSON, synthetic figures only) and their loader | `InnoAndLogic.Scoring.Rules` |

The packages are published as assets of tagged GitHub releases (`vX.Y.Z`), not on nuget.org.

## 2. Building

The SDK version is pinned in `global.json` (.NET 8).

```sh
dotnet restore
dotnet build -c Release
dotnet test -c Release
```

## 3. Conventions

- `net8.0`, nullable reference types on, implicit usings off, warnings treated as errors.
- No LINQ in production code; records instead of tuples; the Result pattern for expected failures.
- All amounts are `decimal`.
- xUnit, tests first. Test cases use synthetic figures only.

## 4. FX Rates

`InnoAndLogic.Scoring.Data` stores daily FX rates against the Canadian dollar in the shared `scoring_shared.fx_rates` table. **The rates are from the Bank of Canada** ([Valet API](https://www.bankofcanada.ca/valet/docs), [terms](https://www.bankofcanada.ca/terms/)); applications that show them name the Bank of Canada as their source. When the Bank of Canada has no rate for a currency, the European Central Bank's reference rate is used, through [Frankfurter](https://frankfurter.dev).

Each score uses the rates of the last month-end strictly before its scoring date.

## 5. License

MIT. See [LICENSE](LICENSE).
