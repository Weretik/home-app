# ADR-0031: Planned expenses are their own table and are recorded into real expenses

| | |
| --- | --- |
| **Status** | Accepted |
| **Date** | 2026-11-26 |
| **Decided by** | the owner |
| **Area** | backend · Expenses module, budget |
| **Related** | [spec expenses/005](../specs/backend/expenses/005-budget-forecast-carryover/README.md), [ADR-0023](0023-month-summary-computed-on-read.md), [ADR-0030](0030-limit-carry-over-like-the-sheet.md) |

## Context

The family wants to write down expenses they expect this month or later (a gift, an annual insurance) to see where the
month and its limits are heading («Прогноз»). The sheet's «План / Факт / Прогноз» block did this with loose cells. A
plan is not money spent: it must not show in the expense list or the month's totals, but it should count against its
category's limits in the forecast. When the money is spent, the plan becomes a real expense. Volume: up to 30 plans a
month.

## Decision drivers

1. **Real figures stay real** — plans never change spent totals or the carry.
2. **Forecast per limit** — plans count against their categories.
3. **One tap to record** — a plan becomes an expense without retyping, exactly once.

## Options considered

| Option | Meets the drivers | Main risk |
| --- | --- | --- |
| **A. A `PlannedExpense` aggregate and a `record` operation that creates the expense and deletes the plan in one save** | 1 ✅ 2 ✅ 3 ✅ | — |
| B. A `planned` flag on `Expense` | 1 ⚠️ (every query must filter it) 2 ✅ 3 ✅ | a forgotten filter mixes plans into totals |
| C. Forecast numbers typed into settings | 1 ✅ 2 ❌ 3 ❌ | no link to categories |

## Decision

**Option A.**

- `PlannedExpense` (`expenses.planned_expenses`): month (first day), name, category (foreign key), payer, amount,
  creation time, `xmin` version. No «outside limits» flag: a plan always counts toward its limits in the forecast.
- CRUD under `/api/expenses/planned`: `Idempotency-Key` on create, `If-Match` on edit, delete without a version,
  `PublicWrite` limit.
- `POST /api/expenses/planned/{id}/record` creates an expense with the plan's payer, category and amount on the given
  date and deletes the plan in the same save, guarded by the plan's version. No `Idempotency-Key`: a repeat finds the
  plan gone and answers 404, so nothing is recorded twice.
- The summary gets a `forecast` (planned, expected expenses, expected result, expected room in the monthly limit) and
  each limit a `planned` sum over its period. Plans never change the carry-over.

## Consequences

- **Better:** expectations and history stay apart; recording is one tap and happens once.
- **Worse / accepted cost:** a retried «record» after a lost answer gets 404 and the client reloads. Recurring plans
  (the sheet's «Платежи») are not modelled.

## How it is checked

`OpenApiDocumentTests` allow-list entry `recordPlannedExpense` ("guarded by the plan's version; a repeat finds the plan
gone"); integration tests for record and its repeat.

## Revisit when

- Recurring payments are wanted (built on this table).

## History

| Date | Change |
| --- | --- |
| 2026-11-26 | Accepted. Was backend ADR 0028. |
| 2026-12-01 | Rewritten in the full ADR template; renumbered. |
