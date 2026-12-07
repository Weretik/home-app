# ADR-0016: One Expenses module owns expenses and incomes, with categories as data

| | |
| --- | --- |
| **Status** | Accepted |
| **Date** | 2026-11-26 |
| **Decided by** | the owner |
| **Area** | backend · Expenses module, data |
| **Related** | [module page](../modules/expenses.md), [spec expenses/001](../specs/backend/expenses/001-entries-and-sheet-import/README.md), [ADR-0005](0005-schema-per-module.md), [Expenses design decisions](../modules/expenses.md#the-google-sheet-is-imported-once-through-a-keyed-idempotent-command) |

## Context

Since October 2026 the family has kept its money in the Google Sheet «Учёт расходов»: a log of expenses («Расходы»)
and a log of incomes («Доходы»), categories in «Справочник», and summaries, limits, plans and savings on other tabs.
It moves to this site first, before shopping, to-dos and gifts. Volumes: about 100 expenses and a handful of incomes a
month, 14 categories that get renamed and merged now and then.

## Decision drivers

1. **Same meaning as the sheet** — the family reads the same totals they read before.
2. **Monthly totals cheap** (PERF1 ≤ 0.4 s) — one indexed query by month.
3. **Categories change without a deploy.**
4. **MOD1** — later tabs (limits, plans, savings) fit in without a second module.

## Options considered

| Option | Meets the drivers | Main risk |
| --- | --- | --- |
| **A. One module `Expenses` with `Expense` and `Income` aggregates and a `Category` table** | 1 ✅ 2 ✅ 3 ✅ 4 ✅ | the module grows large (it did: limits, plans, jar, summary) |
| B. Two modules, `Expenses` and `Incomes` | 1 ✅ 2 ⚠️ (totals across two modules) 3 ✅ 4 ⚠️ | the month summary needs both, through contracts |
| C. One `Entry` aggregate with a sign (expense or income) | 1 ⚠️ 2 ✅ 3 ✅ 4 ✅ | incomes have no category or payment method; nullable fields everywhere |
| D. Categories as an enum | 1 ✅ 2 ✅ 3 ❌ 4 ✅ | every rename is a deploy |

## Decision

**Option A.**

- One module, `Expenses`, schema `expenses`, owns expenses and incomes. Incomes are too small and too tied to monthly
  totals to be a module of their own.
- `Expense`: date, payer (member A, member B or shared), category, amount, payment method, comment. `Income`: date,
  person, amount, comment, no category (the sheet dropped them).
- `Category` is a table: the sheet's 14 categories are inserted by the first migration with fixed ids; expenses
  reference them with a foreign key (same schema).
- Money is `decimal` in code and `numeric(12,2)` in the database, in hryvnias; dates are `DateOnly`.
- Bank cards are not modelled; their numbers stay in comments.
- The sheet's other tabs became later use cases of this module (Expenses design decisions, Expenses design decisions, Expenses design decisions, Expenses design decisions, Expenses design decisions).

## Consequences

- **Better:** monthly totals, limits and plans are computed from two tables with indexed dates.
- **Worse / accepted cost:** the seed in the first migration must never be edited; later category changes go through
  use cases. The module is the largest in the project.

## How it is checked

Expenses unit and integration tests; `DataOwnershipTests` for the schema.

## Revisit when

- Incomes need categories or accounts (added inside this module), or the module passes about 40 use cases and a split
  by area (budget, logs) becomes clearer.

## History

| Date | Change |
| --- | --- |
| 2026-11-26 | Accepted. Was backend ADR 0013. |
| 2026-12-01 | Rewritten in the full ADR template; renumbered. |
