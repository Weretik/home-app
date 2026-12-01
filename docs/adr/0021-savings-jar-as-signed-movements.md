# ADR-0021: The savings jar is a log of signed movements; the balance is never stored

| | |
| --- | --- |
| **Status** | Accepted |
| **Date** | 2026-11-26 |
| **Decided by** | the owner |
| **Area** | backend · Expenses module, data |
| **Related** | [ADR-0016](0016-expenses-module-model.md), [ADR-0023](0023-month-summary-computed-on-read.md), [module page](../modules/expenses.md) |

## Context

The sheet's «Копилка» tab tracks money put aside on one card: each row has a date, a person, an amount with a sign
(plus put in, minus taken out) and a comment; the sheet sums them into a balance and monthly totals. It is the next tab
to move after expenses and incomes. Volume: a few movements a month.

## Decision drivers

1. **Balance never drifts** — an edit of an old movement corrects every later balance.
2. **Same meaning as the sheet.**
3. **PERF1** — the balance and monthly totals are cheap to read.

## Options considered

| Option | Meets the drivers | Main risk |
| --- | --- | --- |
| **A. `SavingsMovement` with a signed amount; balance and totals summed in SQL on read** | 1 ✅ 2 ✅ 3 ✅ (a few rows a month) | reads sum the whole table |
| B. Movements plus a stored running balance | 1 ❌ 2 ✅ 3 ✅ | balance drifts after an edit of an old row |
| C. Two tables, deposits and withdrawals | 1 ✅ 2 ⚠️ 3 ✅ | double code for one idea |
| D. Monthly snapshots | 1 ⚠️ 2 ✅ 3 ✅ | a job to keep snapshots right |

## Decision

**Option A.**

- The jar belongs to the Expenses module: `SavingsMovement`, its own aggregate in `Domain/Savings/`, table
  `expenses.savings_movements`.
- The amount is signed as in the sheet; zero is refused. `SavingsDirection` is derived from the sign and never stored.
  Otherwise the rules of expenses and incomes apply (date range, kopecks, maximum, comment).
- The current balance, a month's opening and closing balance and the monthly deposits and withdrawals are sums in SQL.
- Creates, edits and deletes follow the module's other entries: `Idempotency-Key`, row version, import keys for rows
  from the sheet.

## Consequences

- **Better:** no stored balance can drift.
- **Worse / accepted cost:** each read sums the whole table; at a few rows a month that stays small for years. A
  monthly snapshot table can be added behind the same API if it ever does not.
- A second jar or account would need an account id on the movement: a later decision.

## How it is checked

Domain unit tests for the sign rules; integration tests for the balance after edits and deletes.

## Revisit when

- The jar table passes about 10 000 rows or the summary query shows up in PERF1; or a second jar is needed.

## History

| Date | Change |
| --- | --- |
| 2026-11-26 | Accepted. Was backend ADR 0018. |
| 2026-12-01 | Rewritten in the full ADR template; renumbered. |
