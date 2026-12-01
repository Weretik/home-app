# ADR-0026: A gifted or dropped gift moves to an archive by its status

| | |
| --- | --- |
| **Status** | Accepted |
| **Date** | 2026-11-26 |
| **Decided by** | the owner |
| **Area** | backend · Gifts module |
| **Related** | [ADR-0024](0024-gifts-module-model.md), [ADR-0038](0038-integration-events-through-the-outbox.md) |

## Context

In the sheet a bought gift was greyed out («Куплено») and stayed among the wanted ones, so the list grew with things
that no longer needed attention. The family wants a gifted or bought item to move to «Подаренные», to drop an idea, and
to move it back. What was given is useful next year.

## Decision drivers

1. **Active list holds only what matters.**
2. **Keep history** — what was given and when.
3. **Reversible** — a mistaken «Подарено» can be undone.

## Options considered

| Option | Meets the drivers | Main risk |
| --- | --- | --- |
| **A. A `GiftStatus` on the gift (`Wanted`, `Gifted`, `Dropped`) with its own status operation** | 1 ✅ 2 ✅ 3 ✅ | — |
| B. Delete gifted rows | 1 ✅ 2 ❌ 3 ❌ | history lost |
| C. A separate archive table | 1 ✅ 2 ✅ 3 ⚠️ | moving rows between tables, two shapes |

## Decision

**Option A.**

- A new gift is `Wanted`; an edit keeps the status.
- `PUT /api/gifts/items/{id}/status` with the version in `If-Match` sets a target value, so a repeat changes nothing.
- `gifted_on` is set only while `Gifted`: the day sent, else the day the gift already has, else today in `Europe/Kyiv`.
  Any other status clears it.
- `GET /api/gifts/items?archived=false` returns `Wanted` by priority, nearest occasion and creation; `archived=true`
  returns `Gifted` and `Dropped`, latest gifted day first. Index `ix_gifts_status` serves both.
- The summary counts `Gifted` gifts and their known prices; `Dropped` counts nowhere.

## Consequences

- **Better:** the active list stays short; the archive remembers.
- **Worse / accepted cost:** "today" follows the household's time zone; `gifted_on` without `Gifted` is prevented by the
  domain, not by a database check.

## How it is checked

Gifts domain tests for the status rules; integration tests for the two list filters.

## Revisit when

- The archive needs search or years of history to stay fast (an index on `gifted_on`).

## History

| Date | Change |
| --- | --- |
| 2026-11-26 | Accepted. Was backend ADR 0023. |
| 2026-12-01 | Rewritten in the full ADR template; renumbered. |
