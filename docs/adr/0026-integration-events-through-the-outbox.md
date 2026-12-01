# ADR-0026: Modules tell each other about changes through integration events in the outbox

| | |
| --- | --- |
| **Status** | Accepted |
| **Date** | 2026-11-26 |
| **Decided by** | the owner |
| **Area** | backend · module communication |
| **Related** | [spec gifts/002](../specs/backend/gifts/002-gift-purchase-todo/README.md), [ADR-0002](0002-module-projects-and-contracts.md), [ADR-0005](0005-schema-per-module.md), [ADR-0006](0006-outbox-with-scheduled-tick.md) |

## Context

A gift with a giver and a buy-by date must become a to-do of the giver, and ticking that to-do done must move the gift
to «Подаренные». Gifts and Todos have separate schemas ([ADR-0005](0005-schema-per-module.md)) and may use each other
only through `Contracts` ([ADR-0002](0002-module-projects-and-contracts.md)). A direct call from one handler into the
other module writes two schemas in two transactions: a crash between them leaves the gift and the task out of step.

## Decision drivers

1. **Never out of step for good** — both sides eventually agree, even after a crash.
2. **Each module writes only its own schema.**
3. **No new infrastructure** (COST1).

## Options considered

| Option | Meets the drivers | Main risk |
| --- | --- | --- |
| **A. Integration events: a record in the publisher's `Contracts`, written to its outbox in the same transaction, handled by the consumer with its own DbContext** | 1 ✅ 2 ✅ 3 ✅ | agree only after a tick (≤ 15 min) |
| B. Direct call through a `Contracts` interface inside the request | 1 ❌ 2 ⚠️ 3 ✅ | two transactions, half-done on a crash |
| C. One transaction across both DbContexts | 1 ✅ 2 ❌ 3 ✅ | couples schemas; impossible after extraction |
| D. A message broker | 1 ✅ 2 ✅ 3 ❌ | infrastructure for a few events a week |

## Decision

**Option A.**

- The publisher's message is a plain record in its own `Contracts` (`GiftPurchasePlanned`, `GiftPurchaseClosed` in
  `Gifts.Contracts`; `TodoTaskCompleted` in `Todos.Contracts`). The handler calls `Publish(message)` on its DbContext
  port; the message goes to the module's own `outbox_messages` table in the same transaction as the data.
- `ModuleDbContext.Publish` serialises the message with its registered type name; a publishing module maps the shared
  `OutboxMessage` table into its schema (`HasOutbox`), the one type a module maps from outside.
- The consumer registers its handler (`AddOutboxMessage<TMessage, THandler>(name)`); handlers upsert by a source key and
  check current state, so a repeat is safe; a lost race throws and the outbox retries.
- To break loops, a handler that applies a change it was told about publishes nothing back.

## Consequences

- **Better:** each module still owns its schema; Todos keeps the gift id only as a value (`source_id`).
- **Worse / accepted cost:** gift and task agree within one or two ticks (≤ about 15 minutes). Gifts and Todos know each
  other's `Contracts`, limited to three message types; the graph stays acyclic because `Contracts` reference nothing.
  Messages are contracts: a change adds a new message type instead of renaming a property.

## How it is checked

`DataOwnershipTests` (only `OutboxMessage` allowed from outside); `ModuleBoundaryTests`; integration tests of the
gift → to-do → gift round trip, including a repeated message.

## Revisit when

- Events must arrive within seconds, or more than a handful of event types appear (then consider a shared event
  catalogue).

## History

| Date | Change |
| --- | --- |
| 2026-11-26 | Accepted. Was backend ADR 0035. |
| 2026-12-01 | Rewritten in the full ADR template; renumbered. |
