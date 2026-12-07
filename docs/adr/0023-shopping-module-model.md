# ADR-0023: The Shopping module keeps one item table; list, cart and history are computed on read

| | |
| --- | --- |
| **Status** | Accepted |
| **Date** | 2026-11-26 |
| **Decided by** | the owner |
| **Area** | backend · Shopping module |
| **Related** | [module page](../modules/shopping.md), [spec shopping/001](../specs/backend/shopping/001-shopping-list/README.md), [Shopping design decisions](../modules/shopping.md#text-parsing-and-department-matching-are-pure-domain-services-ported-from-the-bot-with-learned-keywords), [ADR-0006](0006-outbox-with-scheduled-tick.md), quality targets PERF1, OFF1 |

## Context

The shopping list lives in the Google Sheet «🛒 Список покупок» and a Telegram bot: a «Список» tab with Нужно / Куплено,
an «История» tab that a timer fills with items bought more than three hours ago (or on «🧹 Убрать купленные»), and a
«Справочник» of departments and keywords. It moves to the site with notes, an urgent flag, editable departments and
keywords, a history page and a home summary. The API sleeps when idle, so a timer cannot move rows. Two people tick the
same list in the shop.

## Decision drivers

1. **No timer** — the free host has no background work.
2. **Ticks never undo each other** — two people ticking the same item.
3. **PERF1 / OFF1** — the list is fast and works with queued ticks.
4. **The cart setting applies at once**, also to items bought earlier.

## Options considered

| Option | Meets the drivers | Main risk |
| --- | --- | --- |
| **A. One `ShoppingItem` with status `Needed`/`Bought`; list, cart and history placement computed from `BoughtAtUtc`, `ClearedAtUtc` and `CartKeepHours` on read** | 1 ✅ 2 ✅ 3 ✅ 4 ✅ | one table grows with history |
| B. Separate list and history tables, rows moved by the scheduled tick | 1 ⚠️ (15-minute delay) 2 ✅ 3 ✅ 4 ❌ | moved rows can be lost in a failed tick |
| C. Status with a version check on ticks | 2 ❌ | the second tick answers 409 in the shop |

## Decision

**Option A.**

- Module `Shopping`, schema `shopping`; it owns items, departments, keywords and settings.
- Where a bought item shows is computed on every read by `CartWindow` (one rule used in memory and as a LINQ expression
  in SQL). «Убрать купленные» is one conditional `UPDATE` setting `ClearedAtUtc`.
- Setting a status is a target value (no version), so ticks cannot undo each other. Edits and deletes carry `xmin`;
  creates carry an `Idempotency-Key` whose stored outcome is JSON (one add can create, revive and update several items).
- Departments are data with a store-walk order and exactly one fallback («Другое»); items and keywords reference them
  with restrictive foreign keys; deleting a department moves its rows to the fallback in one transaction.
- Frequent items and the summary are grouped in SQL on read.
- The dictionary is seeded from the sheet's «Справочник» with UUID v5 ids.

## Consequences

- **Better:** the cart empties itself at the right moment for every reader; a change of `CartKeepHours` applies at once.
- **Worse / accepted cost:** history grows by a few thousand rows a year (the `(status, bought_at_utc)` index keeps it
  cheap); two simultaneous adds of the same new name can create two rows (history repeats names, so no unique index);
  the keyword search is a plain escaped `LIKE` over ~400 rows without `pg_trgm`, because the production server refused
  `CREATE EXTENSION pg_trgm`.

## How it is checked

`CartWindow` unit tests; Shopping integration tests; `OpenApiDocumentTests` allow-list entries `setShoppingItemStatus`
and `reorderShoppingDepartments` with reasons.

## Revisit when

- `pg_trgm` becomes available or the dictionary passes a few thousand rows; history passes ~50 000 rows.

## History

| Date | Change |
| --- | --- |
| 2026-11-26 | Accepted. Was backend ADR 0031. |
| 2026-12-01 | Rewritten in the full ADR template; renumbered. |
