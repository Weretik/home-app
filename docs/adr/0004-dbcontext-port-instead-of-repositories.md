# ADR-0004: A `DbContext` port per module instead of repositories

| | |
| --- | --- |
| **Status** | Accepted |
| **Date** | 2026-11-16 |
| **Decided by** | the owner |
| **Area** | backend · data access |
| **Related** | [ADR-0002](0002-module-projects-and-contracts.md), [ADR-0005](0005-schema-per-module.md), [ADR-0051](0051-value-objects-and-checked-aggregate-roots.md), quality target PERF1 |

## Context

Handlers need to read and change the module's data. The usual layering puts a repository per entity in front of EF
Core. With EF Core that layer mostly repeats `DbSet` (`GetById`, `Add`, `Remove`), hides the shape of the query
(includes, projections, `AsNoTracking`), and often calls `SaveChanges` itself, which breaks "one save per command".
At the same time `Application` must not depend on the Npgsql driver or on `Infrastructure`.

## Decision drivers

1. **PERF1** (API P95 ≤ 0.4 s) — read queries must be visible and tunable: projections, no tracking, paging in SQL.
2. **One save per command** — a command is one transaction.
3. **Layer rule** — `Application` knows EF Core abstractions at most, never the database driver.
4. **Little code** — no layer that only forwards calls.

## Options considered

| Option | Effort to build | Meets the drivers | Main risk |
| --- | --- | --- | --- |
| **A. A port `I<Module>DbContext` in `Application` with the aggregate roots' `DbSet`s and `SaveChangesAsync`** | one interface per module | 1 ✅ 2 ✅ 3 ✅ 4 ✅ | handlers can write any LINQ, so rules are needed |
| B. A repository per aggregate root plus a unit of work | ~3–5 classes per aggregate | 1 ⚠️ 2 ✅ 3 ✅ 4 ❌ | queries hidden behind methods; repositories grow one method per screen |
| C. Inject the concrete `DbContext` into handlers | none | 1 ✅ 2 ✅ 3 ❌ 4 ✅ | `Application` depends on `Infrastructure` |

## Decision

**Option A.** Each module defines `I<Module>DbContext` in `Application` (for example `IExpensesDbContext`) with a
`DbSet` per aggregate root and `SaveChangesAsync`; `Infrastructure` implements it with the module's `DbContext`.
Handlers write LINQ directly: reads use a projection or `AsNoTracking` and page in SQL; a command saves once.

It wins on drivers 1 and 4; B adds code without protecting anything the tests do not already protect, and C breaks
the layer rule.

## Consequences

- **Better:** queries are visible where they are used and easy to tune; no forwarding layer.
- **Worse / accepted cost:** `Application` depends on `Microsoft.EntityFrameworkCore` abstractions; handlers are
  tested in integration tests against real PostgreSQL (Testcontainers) instead of with mocks.
- **Follow-up:** only aggregate roots get a `DbSet` ([ADR-0051](0051-value-objects-and-checked-aggregate-roots.md)).

## How it is checked

`HandlerRulesTests` (`A_Query_NeverChangesState`, `A_Query_ReadsWithoutTracking_OrThroughAProjection`,
`A_Command_SavesOnce`, `A_PagedList_ServesAtMost100RowsAPage`), `LayerDependencyTests.Application_DoesNotKnowTheDatabaseDriverOrTheWeb`,
`AggregateRootTests.Only_AggregateRoots_HaveADbSet`.

## Revisit when

- A module must run against a store EF Core does not support, or queries are shared by many handlers and start to be
  copied (then a query object, not a repository).

## History

| Date | Change |
| --- | --- |
| 2026-11-16 | Accepted (from the template). Was backend ADR 0004. |
| 2026-12-01 | Rewritten in the full ADR template; the claim about in-memory unit tests corrected (handlers are tested against PostgreSQL); renumbered. |
