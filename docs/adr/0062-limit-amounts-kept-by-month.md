# ADR-0062: Limit amounts are kept by the period they start in, so a change never rewrites the past

| | |
| --- | --- |
| **Status** | Accepted; supersedes the past-amount part of [ADR-0030](0030-limit-carry-over-like-the-sheet.md) and the single amount of [ADR-0022](0022-spending-limits-as-category-sets.md) |
| **Date** | 2026-11-27 |
| **Decided by** | the owner |
| **Area** | backend · Expenses module, budget |
| **Related** | [spec expenses/006](../specs/backend/expenses/006-limit-amounts-by-month/README.md), [ADR-0071](0071-limit-change-applies-from-a-month.md) (web), [ADR-0078](0078-value-objects-and-checked-aggregate-roots.md) |

## Context

[ADR-0030](0030-limit-carry-over-like-the-sheet.md) carried overspend like the sheet and used the current amount of a
limit for past periods too. The family lowers limits from time to time; with one amount per limit every change
rewrote the past: closed months suddenly showed more overspend and pushed a bigger carry into the current month. The
owner asked that every month keeps its own limit.

## Decision drivers

1. **The past stays as it was** after a change.
2. **A mistake can be fixed** from a chosen past month on purpose.
3. **The deploy is safe** — the previous release keeps working while the migration runs.
4. **Few rows and joins** — the steps are always read with the limit.

## Options considered

| Option | Meets the drivers | Main risk |
| --- | --- | --- |
| **A. A list of steps (amount + first day of its period) as a value object, stored as `jsonb` on the limit's row** | 1 ✅ 2 ✅ 3 ✅ 4 ✅ | not filterable in SQL (never needed) |
| B. A child table of amounts per limit | 1 ✅ 2 ✅ 3 ✅ 4 ❌ | joins for every summary |
| C. Snapshot each month's amount by a job | 1 ✅ 2 ⚠️ 3 ✅ 4 ❌ | a job on a host without jobs |
| D. Keep one amount | 1 ❌ | the problem stays |

## Decision

**Option A.**

- A category limit and the monthly limit keep steps: an amount and the first day of the month (or quarter) it starts in.
  A period's amount is the last step starting on or before it.
- A change applies from a chosen period on and replaces later steps; without a chosen period it applies from the
  current one, and an amount already in force there changes nothing. A change of month ↔ quarter starts the history
  again.
- The carry-over walks the periods with each period's own amount; amount 0 resets the carry.
- The steps are the value object `AmountHistory` (a `readonly record struct` since
  [ADR-0078](0078-value-objects-and-checked-aggregate-roots.md)), stored as `jsonb`.
- The migration turned each existing amount into one step from 2000-01-01 and only added columns; the old single-amount
  columns were removed later (add first, remove later).

## Consequences

- **Better:** changing a limit no longer changes earlier months; the budget page can show earlier amounts.
- **Worse / accepted cost:** choosing a past month as the start rewrites that month and later ones (on purpose). The
  savings goal and `LimitsFrom` still have one value.

## How it is checked

`AmountHistory` unit tests; `LimitCarryOver` tests with changing amounts; summary integration tests.

## Revisit when

- The savings goal needs the same history, or limits are filtered by amount in SQL.

## History

| Date | Change |
| --- | --- |
| 2026-11-27 | Accepted. Was backend ADR 0041. |
| 2026-11-29 | `AmountHistory` became a `readonly record struct` (ADR-0078). |
| 2026-12-01 | Rewritten in the full ADR template; renumbered. |
