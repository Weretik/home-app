# ADR-0023: The month summary is computed on every read; no totals are stored

| | |
| --- | --- |
| **Status** | Accepted; extended by [ADR-0030](0030-limit-carry-over-like-the-sheet.md) (carry-over) and [ADR-0031](0031-planned-expenses-for-the-forecast.md) (forecast) |
| **Date** | 2026-11-26 |
| **Decided by** | the owner |
| **Area** | backend · Expenses module, reads |
| **Related** | [ADR-0021](0021-savings-jar-as-signed-movements.md), [ADR-0022](0022-spending-limits-as-category-sets.md), [quality targets](../architecture/quality-targets.md), quality target PERF1 |

## Context

The sheet's «Сводка» tab shows a month at a glance: incomes by person, expenses by payer, the result after the savings
jar, the jar's balance and goal, each limit with what is left and the per-day allowance, the top categories. The home
page needs the same. Every figure depends on expenses, incomes and jar movements of the month (and the quarter for
quarterly limits), which can be added, edited or deleted at any time. Volume: about 100 expenses a month.

## Decision drivers

1. **Never disagrees with the entries** — an edit of an old expense shows at once.
2. **PERF1** — API P95 ≤ 0.4 s.
3. **Household time** — "today" is the family's day in Kyiv, not UTC.

## Options considered

| Option | Meets the drivers | Main risk |
| --- | --- | --- |
| **A. Compute on read: grouped sums in SQL, limit usage and top-5 in memory** | 1 ✅ 2 ✅ (a handful of grouped queries over ≤ a quarter of rows) 3 ✅ | cost grows with data |
| B. Stored monthly totals updated on each write | 1 ⚠️ (every write path must update them) 2 ✅ 3 ✅ | drift after a missed path |
| C. A cached summary invalidated on writes | 1 ⚠️ 2 ✅ 3 ✅ | cache rules; free tier has 1 GB RAM |
| D. A materialised view refreshed by the tick | 1 ❌ (up to 15 min late) 2 ✅ 3 ✅ | stale figures |

## Decision

**Option A.**

- `GetMonthSummary` (`GET /api/expenses/summary?year&month`) computes on every request; nothing is stored or cached.
- `result` = incomes − expenses − the jar's net movement of the month, as in the sheet.
- A monthly limit is measured over the month, a quarterly one over the calendar quarter that holds the month.
- "Today" (days left, per-day allowance) is the current date in `Europe/Kyiv` from the injected `TimeProvider`; the
  per-day allowance is `null` for a period that is not running now.
- The result was compared with the sheet for November 2026.

## Consequences

- **Better:** the summary can never disagree with the entries.
- **Worse / accepted cost:** each request runs several grouped queries; the jar balance sums the whole jar table.
  Measure before storing totals ([quality targets, notes](../architecture/quality-targets.md#notes)).
- The answer depends on the day it is asked; tests set the day through a fake `TimeProvider`.

## How it is checked

Handler tests with a fixed day; PERF1 read from Application Insights for `GET /api/expenses/summary`.

## Revisit when

- The summary's P95 exceeds 0.4 s in measurements; then add monthly totals behind the same endpoint.

## History

| Date | Change |
| --- | --- |
| 2026-11-26 | Accepted. Was backend ADR 0020. |
| 2026-11-26 | Extended by ADR-0030 and ADR-0031. |
| 2026-12-01 | Rewritten in the full ADR template; renumbered. |
