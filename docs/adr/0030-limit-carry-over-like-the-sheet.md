# ADR-0030: Overspend carries over like the sheet, computed on read from a start day

| | |
| --- | --- |
| **Status** | Accepted; the "current amount for past periods" part is superseded by [ADR-0062](0062-limit-amounts-kept-by-month.md) |
| **Date** | 2026-11-26 |
| **Decided by** | the owner |
| **Area** | backend · Expenses module, budget |
| **Related** | [spec expenses/005](../specs/backend/expenses/005-budget-forecast-carryover/README.md), [ADR-0022](0022-spending-limits-as-category-sets.md), [ADR-0023](0023-month-summary-computed-on-read.md), quality target PERF1 |

## Context

The old «Бюджет» sheet does not forget overspend: its column «Перенос с прошлого мес.» takes what a limit went over in
one month from the next month, starting at the day in «Справочник!H2» (2026-11-01). The site measured every period on
its own ([ADR-0022](0022-spending-limits-as-category-sets.md) said overspend is not carried), so a big month looked fine
again on the first of the next one. The family also makes rare, deliberate one-off spends (a fridge, a trip) that
should show in the month's totals but not eat the limits or roll into later months.

## Decision drivers

1. **Same numbers as the sheet** — the family trusts the figures they know.
2. **Never disagrees with entries** — editing an old expense updates every later carry.
3. **PERF1** — the summary stays ≤ 0.4 s P95.
4. **One-off spends** can be kept out of the limits.

## Options considered

| Option | Meets the drivers | Main risk |
| --- | --- | --- |
| **A. Walk the sheet's carry formula in memory over one grouped query since `LimitsFrom`; an `OutsideLimits` flag on expenses** | 1 ✅ 2 ✅ 3 ✅ (~14 × 12 rows a year) 4 ✅ | read grows with time |
| B. Store the carry per limit and month, updated on writes | 1 ✅ 2 ⚠️ 3 ✅ 4 ✅ | every edit of an old month must recompute later rows |
| C. No carry (keep ADR-0022) | 1 ❌ 2 ✅ 3 ✅ 4 ⚠️ | overspend forgotten each month |

## Decision

**Option A.**

- Carry follows the sheet exactly: from the first counted period, `carry(next) = max(0, carry + spent − limit)`. For the
  asked period: `carriedIn` = carry, `left = amount − spent − carriedIn`, `percent = round((spent + carriedIn) / amount × 100)`,
  `carriesOut = max(0, spent + carriedIn − amount)`. Unspent money never carries forward.
- Monthly limits step by month, quarterly by quarter. The first counted period is the first month starting on or after
  `BudgetSettings.LimitsFrom` (or the quarter holding it); earlier periods carry nothing.
- The monthly limit on all expenses («ИТОГО») carries the same way.
- `LimitsFrom` is a column of the settings row, seeded with 2026-11-01, editable through `PUT /api/expenses/budget/settings`.
- An expense can be marked `OutsideLimits` («Не в лимиты»): it counts in the month's totals, by payer, in top categories
  and the result, but in no limit and no carry; the summary reports their count and sum.
- Nothing new is stored: one grouped query per category and month from the quarter holding `LimitsFrom`, walked by the
  pure function `LimitCarryOver` in `Domain/Budget`.

## Consequences

- **Better:** the site shows what the sheet showed; editing an old month updates every later carry.
- **Worse / accepted cost:** the read spans all months since `LimitsFrom` (about 14 × 12 rows a year). Moving
  `LimitsFrom` forward is the way to start over.
- **Changed later:** past periods use the amount of their own month ([ADR-0062](0062-limit-amounts-kept-by-month.md)).

## How it is checked

`LimitCarryOver` unit tests (the sheet's November figures as cases); summary integration tests.

## Revisit when

- The summary's P95 nears 0.4 s, or the family wants unspent money to carry forward.

## History

| Date | Change |
| --- | --- |
| 2026-11-26 | Accepted. Was backend ADR 0027. |
| 2026-11-27 | The past-amount part superseded by ADR-0062. |
| 2026-12-01 | Rewritten in the full ADR template; renumbered. |
