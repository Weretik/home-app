# ADR-0002: Five projects per module; other modules are used only through `Contracts`

| | |
| --- | --- |
| **Status** | Accepted; amended by [ADR-0054](0054-mcp-tools-served-by-each-module.md) (an optional sixth project, `<Module>.Mcp`) |
| **Date** | 2026-11-16 |
| **Decided by** | the owner |
| **Area** | backend · structure |
| **Related** | [ADR-0001](0001-modular-monolith.md), [ADR-0026](0026-integration-events-through-the-outbox.md), [ADR-0041](0041-current-member-through-identity-contracts.md), quality targets MOD2, MOD3 |

## Context

A modular monolith ([ADR-0001](0001-modular-monolith.md)) is only modular while one module cannot use the inside of
another. Folders and namespaces do not stop that: any `public` class can be used from anywhere in the same project.
With seven modules and AI-assisted changes, a wrong reference would slip in unnoticed in review. The boundary has to be
visible to the compiler and to the tests.

## Decision drivers

1. **MOD2** — a broken boundary turns CI red in the same pull request.
2. **MOD3** — any file is at most two steps from the module map: the same layers in every module.
3. **Domain purity** — business rules know no EF Core, ASP.NET Core or HTTP.
4. **Small public surface** — what other modules may use is one small project, easy to review.

## Options considered

| Option | Effort to build | Effort to run | Meets the drivers | Main risk |
| --- | --- | --- | --- | --- |
| **A. Five projects per module: `Domain`, `Application`, `Infrastructure`, `Api`, `Contracts`** | 5 projects per module, by a recipe | more projects to build (~40) | 1 ✅ 2 ✅ 3 ✅ 4 ✅ | more ceremony for small modules |
| B. One project per module, folders for layers, `internal` for the inside | 1 project per module | fastest build | 1 ⚠️ 2 ✅ 3 ❌ 4 ⚠️ | `internal` does not separate Domain from EF Core inside the project |
| C. Three projects per module (`Core`, `Infrastructure`, `Api`), contracts inside `Core` | 3 per module | medium | 1 ⚠️ 2 ✅ 3 ⚠️ 4 ❌ | other modules see the whole `Core`, domain included |

### A. Five projects

- **Good:** the compiler refuses a reference that is not in the `.csproj`; `Domain` cannot reference EF Core because
  its project has no such package; `Contracts` is the only thing another module may reference, so a contract change is
  visible in one small project.
- **Bad:** 35 module projects plus shared ones; a tiny module still has five.

### B. One project per module

- **Good:** least ceremony.
- **Bad:** layers become a convention only; `internal` hides the module from others but not its domain from EF Core.

## Decision

**Option A.** Every module has `Domain`, `Application`, `Infrastructure`, `Api` and `Contracts`.

- A module may reference another module's `Contracts` and nothing else from it.
- `Contracts` hold interfaces, records and integration events and reference no other module (leaf projects).
- `Host.Api` references only the modules' `Api` projects and composes them.
- Layer direction inside a module: `Api → Application → Domain`, `Infrastructure → Application`; `Domain` depends on
  no framework.

It wins because drivers 1–3 become compile errors or tests instead of review comments.

## Consequences

- **Better:** a forbidden dependency does not compile; the tests catch the rest. Every module looks the same, so a file
  is found in two steps.
- **Worse / accepted cost:** ~40 projects in `HomeApp.slnx`; a new module is created by the recipe in
  [api/README.md](../../api/README.md#add-a-module), not by hand.

## How it is checked

`ModuleBoundaryTests.A_Module_ReferencesOtherModules_OnlyThroughTheirContracts`,
`Contracts_AreLeaf_Projects_ThatOtherModulesCanDependOnSafely`, `Every_Module_HasAllFiveLayers`;
`LayerDependencyTests` (`Domain_DependsOnNoFrameworks`, `Application_DoesNotKnowTheDatabaseDriverOrTheWeb`,
`Infrastructure_DoesNotDependOnApi`, `The_Host_OnlyComposes_…`).

## Revisit when

- A module stays below about five use cases for months and the five projects only add noise: consider folding it
  into another module rather than shrinking the rule.

## History

| Date | Change |
| --- | --- |
| 2026-11-16 | Accepted (from the template). Was backend ADR 0002. |
| 2026-12-01 | Rewritten in the full ADR template; renumbered into the single series. |
| 2026-12-10 | Amended by ADR-0054: a module with MCP tools adds an optional `<Module>.Mcp` project. |
