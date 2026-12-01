# ADR-0027: Gift categories are editable data with a seeded start

| | |
| --- | --- |
| **Status** | Accepted |
| **Date** | 2026-11-26 |
| **Decided by** | the owner |
| **Area** | backend · Gifts module, data |
| **Related** | [ADR-0024](0024-gifts-module-model.md), [ADR-0029](0029-gifts-import-as-sql-script.md), [ADR-0016](0016-expenses-module-model.md) |

## Context

The sheet sorted gifts into categories (Техника, Дом и уют, Кухня …). The family wants to add, rename and delete them
in the section's settings. Expenses has its own categories, which mean something else (what money was spent on).

## Decision drivers

1. **Change without a release.**
2. **No dangling references** — a gift never points at a missing category.
3. **Importable** — the one-time import refers to fixed category ids.

## Options considered

| Option | Meets the drivers | Main risk |
| --- | --- | --- |
| **A. `gifts.categories` table, 11 rows seeded with fixed ids, edited in the app; delete refused while used** | 1 ✅ 2 ✅ 3 ✅ | no merge operation |
| B. An enum | 1 ❌ 2 ✅ 3 ✅ | every change is a deploy |
| C. Share the expense categories | 1 ✅ 2 ✅ 3 ⚠️ | different meaning; cross-module coupling |
| D. Free-text category on the gift | 1 ✅ 2 ⚠️ 3 ✅ | typos split categories |

## Decision

**Option A.**

- `gifts.categories` (`id`, `name` unique ≤ 100, `sort_order`), owned by Gifts.
- The first migration inserts 11 starting categories with fixed ids (sort orders 10–110); the seed is never edited.
- Add (at the end: last sort order + 10, `Idempotency-Key`), rename (a target value, no version), delete. A taken name
  answers 409 `gifts.category_name_taken` (unique index `ux_categories_name`).
- A category used by any gift, archived ones included, cannot be deleted: 409 `gifts.category_in_use`. The handler
  checks first; the `restrict` foreign key refuses a racing delete, answered with the same 409.

## Consequences

- **Better:** categories change without a release and are never dangling.
- **Worse / accepted cost:** deleting a used category means moving its gifts first.

## How it is checked

Gifts integration tests for the two 409 codes and the racing delete.

## Revisit when

- Merging categories becomes a regular task (then a merge operation).

## History

| Date | Change |
| --- | --- |
| 2026-11-26 | Accepted. Was backend ADR 0024. |
| 2026-12-01 | Rewritten in the full ADR template; renumbered. |
