# ADR-0005: One PostgreSQL database with a schema per module, no foreign keys across schemas

| | |
| --- | --- |
| **Status** | Accepted |
| **Date** | 2026-11-16 |
| **Decided by** | the owner |
| **Area** | backend · data |
| **Related** | [ADR-0001](0001-modular-monolith.md), [ADR-0014](0014-postgres-at-hosting-provider.md), [ADR-0019](0019-migrations-as-bundles-in-deploy.md), [ADR-0038](0038-integration-events-through-the-outbox.md), quality target COST1 |

## Context

Each module must own its data so it can change its tables freely and could later move out
([ADR-0001](0001-modular-monolith.md)). The family already pays for one PostgreSQL database at the hosting provider
([ADR-0014](0014-postgres-at-hosting-provider.md)); a second server costs money. Data volumes are small: about 1 200
expenses a year, a few hundred notes and gifts.

## Decision drivers

1. **COST1** — no second database server.
2. **Ownership** — a module's tables are changed only by its own migrations.
3. **Extractable** — a module's data can move to its own database without untangling constraints.
4. **Simple local setup** — one `docker compose up`.

## Options considered

| Option | Cost per month | Meets the drivers | Main risk |
| --- | --- | --- | --- |
| **A. One database, a schema per module, own `DbContext`, migrations and history table, no cross-schema foreign keys** | 0 ₴ extra | 1 ✅ 2 ✅ 3 ✅ 4 ✅ | consistency across modules is eventual |
| B. One database, one schema, one `DbContext` for all | 0 ₴ | 1 ✅ 2 ❌ 3 ❌ 4 ✅ | any module joins any table; one migration stream |
| C. A database per module | 7 databases: at the provider, extra cost or limits | 1 ❌ 2 ✅ 3 ✅ 4 ⚠️ | cost and 7 connection strings |
| D. Schema per module, with foreign keys across schemas | 0 ₴ | 1 ✅ 2 ⚠️ 3 ❌ 4 ✅ | modules locked together by constraints |

## Decision

**Option A.** All modules share one database. Each has its own schema (`identity`, `expenses`, `shopping`, `todos`,
`gifts`, `notes`, `notifications`), its own `DbContext`, its own migrations and its own `__EFMigrationsHistory` table in
its schema. A module keeps another module's ids as plain values; there are no foreign keys between schemas. Changes
that must reach another module travel as integration events ([ADR-0038](0038-integration-events-through-the-outbox.md)).

## Consequences

- **Better:** one connection string; a module's tables can move without touching others; migrations of one module
  never touch another schema.
- **Worse / accepted cost:** no database check that, for example, a to-do's gift still exists; the outbox and the
  handlers keep the data in step within one tick (15 minutes).

## How it is checked

`DataOwnershipTests.A_Module_MapsOnlyItsOwnTypes_InItsOwnSchema` and `The_Migrations_MatchTheModel`.

## Revisit when

- One module's load or size starts to slow the others (then that module gets its own database), or the provider
  starts charging per schema.

## History

| Date | Change |
| --- | --- |
| 2026-11-16 | Accepted (from the template). Was backend ADR 0005. |
| 2026-12-01 | Rewritten in the full ADR template with this project's schemas; renumbered. |
