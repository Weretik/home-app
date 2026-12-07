# ADR-0001: One deployable API built as a modular monolith, not microservices

| | |
| --- | --- |
| **Status** | Accepted |
| **Date** | 2026-11-16 |
| **Decided by** | the owner |
| **Area** | backend · structure |
| **Related** | [ADR-0002](0002-module-projects-and-contracts.md), [ADR-0005](0005-schema-per-module.md), [ADR-0013](0013-azure-free-hosting.md), quality targets COST1, MOD1, MOD2 |

## Context

The API serves a family: under 1 request per second, about 100 expenses a month, hundreds of notes. It replaces a set
of Google Sheets and Apps Script bots, so it covers several unrelated areas (budget, shopping, to-dos, gifts, notes,
the Telegram bot, sign-in) that will keep growing one section at a time. One developer builds and runs it. Hosting must
cost nothing on top of the database ([ADR-0013](0013-azure-free-hosting.md)): one App Service F1 instance with 60 CPU
minutes a day, no slots and no always-on.

The project is also the owner's practice ground for architecture, so the boundaries between the areas must be real
and checked, not only folders.

## Decision drivers

1. **COST1** — 0 ₴ a month on top of the paid database: one free App Service, no broker, no second server.
2. **MOD1** — a new section is added by a recipe in one evening.
3. **MOD2** — breaking a boundary turns CI red in the same pull request.
4. **One developer** — one thing to deploy, debug and keep updated.
5. **Room to grow** — a busy area can later move out without a rewrite.

## Options considered

| Option | Cost per month | Effort to build | Effort to run | Meets the drivers | Main risk |
| --- | --- | --- | --- | --- | --- |
| **A. Modular monolith: one API, modules with their own data and a public `Contracts` surface** | 0 ₴ (one F1 app) | template exists; ~1 evening per module | one deploy | 1 ✅ 2 ✅ 3 ✅ 4 ✅ 5 ✅ | boundaries erode if not tested |
| B. Microservices, one per area (7 services) | 7 apps: F1 allows few apps per plan and each sleeps separately; a broker from ~$10 | ~3–5× more: contracts over HTTP, retries, sagas | 7 deploys, 7 logs, distributed tracing | 1 ❌ 2 ⚠️ 3 ✅ 4 ❌ 5 ✅ | cost and operations far above the load |
| C. Classic layered monolith (one Domain, one Application, one Infrastructure for everything) | 0 ₴ | lowest at the start | one deploy | 1 ✅ 2 ⚠️ 3 ❌ 4 ✅ 5 ❌ | every part reaches into every other; nothing to extract later |
| D. Serverless functions per use case | 0 ₴ in free grants | high: cold starts per function, shared code in packages | many functions | 1 ✅ 2 ❌ 3 ❌ 4 ⚠️ 5 ⚠️ | transactions across functions; no module boundary |

### A. Modular monolith

- **Good:** one process, in-process calls and local transactions; one deploy and one log; module boundaries are
  compiler- and test-enforced ([ADR-0002](0002-module-projects-and-contracts.md)); a module can move out later because it
  already owns its schema ([ADR-0005](0005-schema-per-module.md)) and talks through `Contracts` and the outbox.
- **Bad:** more projects than a plain monolith (five per module); discipline is needed, so the rules need tests.

### B. Microservices

- **Good:** independent deploys and scaling.
- **Bad:** for a family's load nothing needs to scale independently; network calls, eventual consistency everywhere,
  and seven sleeping free apps would each have a cold start.

### C. Layered monolith

- **Good:** the least code on day one.
- **Bad:** with seven areas it turns into one tangle; no test can say what belongs where.

## Decision

**Option A.** One ASP.NET Core API (`api/src/Host/Host.Api`) composes seven modules (`Identity`, `Expenses`, `Shopping`,
`Todos`, `Gifts`, `Notes`, `Notifications`) and four shared `BuildingBlocks` projects. Each module owns its use cases,
its domain and its database schema and exposes only its `Contracts`. Modules run in one process and share one
PostgreSQL database, but behave as if they could not see each other: side effects across modules go through
integration events in the outbox ([ADR-0026](0026-integration-events-through-the-outbox.md)).

A and C both cost nothing; A wins on drivers 2, 3 and 5, which C cannot meet. B and D fail the cost and one-developer
drivers at this load.

## Consequences

- **Better:** one deploy, one log stream, one database transaction per command; a module is added by the recipe in
  [api/README.md](../../api/README.md#add-a-module) (7 modules so far, each added the same way).
- **Worse / accepted cost:** 40 projects in the solution; the rules must be enforced by tests, otherwise they erode.
- **Follow-up work:** the architecture tests ([ADR-0010](0010-folder-rules-enforced-by-tests.md),
  [ADR-0021](0021-every-rule-checked-by-a-test.md)) are part of this decision.

## How it is checked

`ModuleBoundaryTests` (`A_Module_ReferencesOtherModules_OnlyThroughTheirContracts`, `Every_Module_HasAllFiveLayers`,
`Every_Module_IsComposedByTheHost`), `DataOwnershipTests` and `HostRulesTests` run in CI on every pull request.

## Revisit when

- One module needs a different scale, runtime or release pace than the rest (for example the MCP server or a heavy AI
  job): extract that module only.
- More than one team works on the code.

## History

| Date | Change |
| --- | --- |
| 2026-11-16 | Accepted (from the template). Was backend ADR 0001. |
| 2026-12-01 | Rewritten in the full ADR template with the options and drivers; renumbered into the single series. |
