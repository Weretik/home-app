# ADR-0020: Edits are guarded by a row version taken from PostgreSQL `xmin`

| | |
| --- | --- |
| **Status** | Accepted |
| **Date** | 2026-11-26 |
| **Decided by** | the owner |
| **Area** | backend · data, concurrency |
| **Related** | [ADR-0007](0007-idempotency-key-for-creates.md), [ADR-0046](0046-editing-in-dialogs-with-idempotency-and-versions.md), [rules: Data](../rules/backend.md#data) |

## Context

The family members edit the same expenses, incomes and savings movements, often from two phones at once, and the
offline queue can send an edit minutes later. Without a guard the later save silently overwrites the earlier one (a
lost update). The backend rules ask for a named race guard on shared state.

## Decision drivers

1. **No lost updates** — a stale edit is refused, never applied.
2. **Nothing to maintain** — no counter to increment by hand, no trigger.
3. **Clear answer to the client** — a stale edit gets a stable code, so the web app reloads and lets the person retry.

## Options considered

| Option | Effort | Meets the drivers | Main risk |
| --- | --- | --- | --- |
| **A. `Version` mapped with `IsRowVersion()` to PostgreSQL's system column `xmin`, sent in `If-Match`** | one property per aggregate | 1 ✅ 2 ✅ 3 ✅ | PostgreSQL-specific |
| B. An own `version int` column incremented in code | a column and a migration per table | 1 ✅ 2 ❌ 3 ✅ | a forgotten increment loses the guard |
| C. `updated_at` timestamp compared on save | a column | 1 ⚠️ (two saves in the same millisecond) 2 ⚠️ 3 ✅ | clock resolution |
| D. Last write wins | none | 1 ❌ 2 ✅ 3 ❌ | silent overwrites |
| E. Pessimistic lock while a dialog is open | high | 1 ✅ 2 ❌ 3 ⚠️ | locks left by closed phones |

## Decision

**Option A.**

- Each edited aggregate has `Version` (`uint`) mapped to `xmin`, which PostgreSQL changes on every update.
- List items expose `version`; `PUT` sends it in `If-Match` (quoted or not; missing or unreadable is 400).
- The handler compares the sent version with the loaded row, and EF Core adds `xmin` to the `UPDATE` condition; either
  mismatch answers 409 `<module>.changed_meanwhile`.
- Deletes are not version-checked: deleting a row someone just edited is what the person asked for.
- Every later module reuses the pattern for its edits.

## Consequences

- **Better:** lost updates are prevented without an extra column, trigger or counter.
- **Worse / accepted cost:** `xmin` changes on any update of the row, including one made outside the API (a script in
  DBeaver), so an edit started before it answers 409; moving away from PostgreSQL would need a real version column. The
  version is a concurrency token, not an HTTP `ETag` for caching.

## How it is checked

`OpenApiDocumentTests.Every_Create_TakesAnIdempotencyKey_AndEvery_Edit_TheVersion` (exceptions listed with a reason,
for example ticks that are target values); integration tests of the 409 path in each module.

## Revisit when

- The database changes, or an entity is edited so often by both members that 409s become annoying (then merge the
  fields instead of refusing).

## History

| Date | Change |
| --- | --- |
| 2026-11-26 | Accepted. Was backend ADR 0017. |
| 2026-12-01 | Rewritten in the full ADR template with options; renumbered. |
