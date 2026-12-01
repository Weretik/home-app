# ADR-0022: Spending limits are named, overlapping sets of categories stored in the module

| | |
| --- | --- |
| **Status** | Accepted; the part on carrying overspend is superseded by [ADR-0030](0030-limit-carry-over-like-the-sheet.md), the single current amount by [ADR-0062](0062-limit-amounts-kept-by-month.md) |
| **Date** | 2026-11-26 |
| **Decided by** | the owner |
| **Area** | backend · Expenses module, data |
| **Related** | [ADR-0016](0016-expenses-module-model.md), [ADR-0023](0023-month-summary-computed-on-read.md), [module page](../modules/expenses.md) |

## Context

The sheet's «Бюджет» tab sets how much may be spent, and «Сводка» compares it with what was spent. Its limits do not
map one to one onto categories: «Еда и быт» is Продукты plus Быт; two limits («Уход и косметика», «Зоотовары») are per
quarter; «Другое» counts ten categories, three of which also have a limit of their own. The sheet also has a limit on
all expenses of a month and a goal for the savings jar. The family wants to change these numbers on the site.

## Decision drivers

1. **Express every limit of the sheet** — overlaps and quarterly periods included.
2. **Change numbers without code.**
3. **Few rows** — numbers change rarely; no copying per month.

## Options considered

| Option | Meets the drivers | Main risk |
| --- | --- | --- |
| **A. `SpendingLimit` aggregate: name, period (`Month`/`Quarter`), amount, a set of category ids; limits may overlap** | 1 ✅ 2 ✅ 3 ✅ | an array without a foreign key |
| B. A limit column on `Category` | 1 ❌ (no limit over several categories, no overlaps) 2 ✅ 3 ✅ | — |
| C. A budget per month copied forward | 1 ✅ 2 ✅ 3 ❌ | a copy job and 12× the rows |
| D. A join table limit ↔ category | 1 ✅ 2 ✅ 3 ✅ | one more table for a set that is always read whole |

## Decision

**Option A.**

- The budget is in `Expenses/Domain/Budget/`. `SpendingLimit`: a name, a `LimitPeriod` (calendar `Month` or
  `Quarter`), a positive amount and a set of at least one category id, each once. A category may count towards any
  number of limits. Spent = the expenses in its categories over its period, whoever paid.
- The category ids are a `uuid[]` column of `expenses.spending_limits`, read as a set, never joined on; handlers check
  every id is a stored category on create and edit. Categories cannot be deleted today; when they can, the delete must
  handle the limits that name them.
- `BudgetSettings` is a singleton row with the monthly limit on all expenses and the savings goal (`0` = none).
- Writes follow the module: `Idempotency-Key` on create, `xmin` in `If-Match` on edits, the `PublicWrite` rate limit.
- The `Budget` migration seeds the sheet's limits and settings with SQL (EF seed data cannot hold the array without a
  model change on every build).

## Consequences

- **Better:** every limit of the sheet is expressed without special cases; new combinations need no code.
- **Worse / accepted cost:** the array can name a category that no longer exists; the write check and the absence of
  category deletes keep it consistent for now.
- **Changed later:** overspend carries over ([ADR-0030](0030-limit-carry-over-like-the-sheet.md)); amounts are kept by
  month ([ADR-0062](0062-limit-amounts-kept-by-month.md)).

## How it is checked

Domain tests of `SpendingLimit`; integration tests of limit writes and of the month summary.

## Revisit when

- Categories become deletable (then the delete updates the limits), or a limit needs more than a month or quarter.

## History

| Date | Change |
| --- | --- |
| 2026-11-26 | Accepted with "no carry-over" and one current amount. Was backend ADR 0019. |
| 2026-11-26 | Carry-over part superseded by ADR-0030. |
| 2026-11-27 | Current-amount part superseded by ADR-0062. |
| 2026-12-01 | Rewritten in the full ADR template; renumbered. |
