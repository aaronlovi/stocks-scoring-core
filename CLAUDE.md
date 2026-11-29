# stocks-scoring-core

Shared value-scoring rules for EDGAR (StocksScraper) and tsx-aggregator, shipped as the `InnoAndLogic.Scoring.*` packages.

## Table of Contents

- [1. Design Documents](#1-design-documents)
- [2. Conventions](#2-conventions)
- [3. Workflow](#3-workflow)

## 1. Design Documents

The requirements, high-level design and low-level design (the spec) live in the Obsidian vault (path in `~/.claude/.env`), folder `Stocks Research/Shared Scoring/`. The LLD's section 13.2 lists the tasks C1–C21. Never change a threshold or a rule on your own: if the LLD is wrong or unclear, ask Aaron with options and a recommendation, and record an approved change in the vault.

## 2. Conventions

- `net8.0` (SDK pinned in `global.json`), `ImplicitUsings` off, `Nullable` on, `TreatWarningsAsErrors`.
- No LINQ in production code (fine in tests); records, never tuples; the Result pattern for expected failures; `decimal` for every amount.
- Every enum member and every record field has a one-line doc comment (`~/.claude/rules/csharp.md`).
- `InnoAndLogic.Scoring.Rules` has no package references (its build fails if one is added); only `.Data` references `InnoAndLogic.Persistence`.
- xUnit with descriptive test names, no FluentAssertions; meaningful names when deconstructing dictionaries.
- Test cases use synthetic figures only: the repository is public.

## 3. Workflow

- Each task: tests first, then code, until the build is clean and the tests pass; then the nine-question review of LLD 13.1, answered from the task's own diff; fixes with tests; present to Aaron; one conventional commit.
- Commit straight to `master`. No pushes, tags, releases or GitHub repository changes without Aaron's explicit OK.
- Build and test: `dotnet build -c Release` and `dotnet test -c Release`.
