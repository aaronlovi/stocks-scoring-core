# stocks-scoring-core

Shared value-scoring rules for EDGAR (StocksScraper) and tsx-aggregator, shipped as the `InnoAndLogic.Scoring.*` packages.

## Table of Contents

- [1. Design Documents](#1-design-documents)
- [2. Conventions](#2-conventions)
- [3. Workflow](#3-workflow)

## 1. Design Documents

The requirements, high-level design and low-level design (the spec) live in the Obsidian vault (path in `~/.claude/.env`), folder `Stocks Research/Shared Scoring/`. The LLD's section 13.2 lists the tasks C1–C21. Never change a threshold or a rule on your own: if the LLD is wrong or unclear, ask Aaron with options and a recommendation, and record an approved change in the vault.

## 2. Conventions

The general C# rules are in `~/.claude/rules/csharp.md` (implicit usings off, nullable on, warnings as errors, no LINQ in production code, records not tuples, the Result pattern, `decimal`, doc comments on enum members and record fields, xUnit test-first). This repository adds:

- `net8.0`, with the SDK pinned in `global.json`.
- `InnoAndLogic.Scoring.Rules` has no package references (its build fails if one is added); only `.Data` references `InnoAndLogic.Persistence`.
- Test cases use synthetic figures only: the repository is public.

## 3. Workflow

- Each task: tests first, then code, until the build is clean and the tests pass; then the nine-question review of LLD 13.1, answered from the task's own diff; fixes with tests; present to Aaron; one conventional commit.
- Commit straight to `master`. No pushes, tags, releases or GitHub repository changes without Aaron's explicit OK.
- Build and test: `dotnet build -c Release` and `dotnet test -c Release`.
- Dev packages for a consumer before a tag: `scripts/pack-local.sh <consumer packages folder> <N>` builds `1.0.0-dev.N`.
- Releases (only with Aaron's OK): an **annotated** tag `git tag -a vX.Y.Z -m "<notes>"`, pushed; CI packs that version and attaches the `.nupkg` and `.snupkg` files to the GitHub release (`--notes-from-tag` needs the annotation).
- Database tests (`[PostgresFact]`) skip unless `SCORING_TEST_POSTGRES` holds a connection string to a scratch database. Never point it at EDGAR's or tsx's databases; use a throwaway cluster (`initdb` into the scratchpad, TCP only, deleted after).
