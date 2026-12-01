# ADR-0071: A limit change says from which month it applies

| | |
| --- | --- |
| **Status** | Accepted |
| **Date** | 2026-11-27 |
| **Decided by** | the owner |
| **Area** | web · Expenses, settings |
| **Related** | [web SDD expenses/006](../specs/web/expenses/006-limit-amounts-by-month/README.md), [ADR-0062](0062-limit-amounts-kept-by-month.md) (API) |

## Context

The API keeps each limit's amount by the month it starts in ([ADR-0062](0062-limit-amounts-kept-by-month.md)). A new
amount of a category limit or the monthly limit must be able to start this month, next month or from a past month,
while a rename or a change of the savings goal must not touch the history. The settings page must not become a history
editor.

## Decision drivers

1. **Past months stay as they were** unless the member picks a past month on purpose.
2. **One field** on the existing edit form, no new screen.
3. **A save that changes no amount sends no month.**

## Options considered

| Option | Effort | Meets the drivers | Main risk |
| --- | --- | --- | --- |
| **A. One month field «Діє з» (default: this month in Kyiv), sent only when the amount or month changed** | ~3 h | 1 ✅ 2 ✅ 3 ✅ | a past month rewrites that month (the hint says so) |
| B. A history editor with every step | ~1 day | 1 ✅ 2 ❌ 3 ✅ | a large screen for a rare action |
| C. Every change applies from the current month, no field | ~1 h | 1 ⚠️ 2 ✅ 3 ❌ | cannot plan next month's limit |

## Decision

**Option A.**

- Editing an amount shows «Діє з», defaulting to the current month in Kyiv. The request carries its first day only when
  the amount differs from the one in force or the month was moved; the API replaces every step from that period on.
  Creating a limit has no such field.
- The page shows the step in force, the amount before it and the next change saved ahead as captions; the full list
  stays in the API.
- The month is `YYYY-MM` text in the form, converted in the request mappers; the default-month and earlier-step helpers
  are pure and unit-tested.

## Consequences

- **Better:** a rename or a savings goal save never touches the past or a change saved ahead; next month's limit can be
  planned.
- **Worse / accepted cost:** picking a past month rewrites that month on purpose.
- **Follow-up work:** a full history view, if ever needed, can be built on the same `amounts` field.

## How it is checked

Unit tests of the month helpers and the request mappers; feature tests of the limit dialog.

## Revisit when

- The family asks to see or edit the whole history of a limit.

## History

| Date | Change |
| --- | --- |
| 2026-11-27 | Accepted. Was web ADR 0018. |
| 2026-12-01 | Rewritten in the full ADR template; renumbered. |
