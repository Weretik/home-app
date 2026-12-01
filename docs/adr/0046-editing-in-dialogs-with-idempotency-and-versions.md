# ADR-0046: Editing happens in dialogs, with an `Idempotency-Key`, `If-Match` versions and signed colours

| | |
| --- | --- |
| **Status** | Accepted; the invalidation bullet is amended by [ADR-0048](0048-writes-refresh-their-backend-module.md) |
| **Date** | 2026-11-26 |
| **Decided by** | the owner |
| **Area** | web · forms, writes |
| **Related** | [ADR-0007](0007-idempotency-key-for-creates.md), [ADR-0020](0020-row-version-via-xmin-for-edits.md), [design rules](../rules/design.md), quality target OFF2 |

## Context

Expenses, incomes and the savings jar are written from the site instead of the sheet. Two people edit the same month,
often from phones on a weak connection: a tap on «Зберегти» can be sent twice, and one person can change a row the other
has open. The backend protects creates with an `Idempotency-Key` and edits with the row's version in `If-Match`
(409 when changed meanwhile). The jar stores signed amounts.

## Decision drivers

1. **No doubles** — a double tap or a retry never creates a second entry.
2. **No silent overwrites** — a stale edit is refused and explained.
3. **The list stays in view** while editing (phone first).
4. **One form pattern** reused by every section.

## Options considered

| Option | Meets the drivers | Main risk |
| --- | --- | --- |
| **A. Add and edit in a dialog (full screen on a phone), delete with a confirmation; one key per opened form and data; version in `If-Match`** | 1 ✅ 2 ✅ 3 ✅ 4 ✅ | — |
| B. Separate edit pages with routes | 1 ✅ 2 ✅ 3 ❌ 4 ✅ | the list and month are lost while editing |
| C. Inline editing in the list | 1 ⚠️ 2 ✅ 3 ✅ 4 ❌ | hard on a phone; many partial saves |

## Decision

**Option A.**

- Add and edit open a dialog over the list; delete asks in a small confirmation dialog; rows have a «⋮» menu.
- Writes are TanStack Query mutations in the feature's `*-api.ts`; a success refreshes the module's queries
  ([ADR-0048](0048-writes-refresh-their-backend-module.md)); a 404 or `changed_meanwhile` also reloads, and the form
  says so.
- A create sends an `Idempotency-Key`: one key per opened form and set of data; a retry of the same data reuses it,
  changed data takes a new one (`useIdempotencyKey`).
- An edit sends the row's `version` in `If-Match`; the client never resolves a conflict itself: it shows «Запис змінили
  в іншому місці — оновіть і спробуйте знову» and reloads.
- Form logic is shared (`useEntryForm`): the form's own checks first, then the API's field errors under the same
  fields; a 429 says there were too many changes in a row.
- Signed jar amounts are shown with «+» or «−», plus in `primary` blue and minus in `error` red; the form asks for the
  direction and a positive amount.
- A save in progress locks the button and the dialog cannot close until it ends.

## Consequences

- **Better:** retries are safe and stale edits never overwrite; a new editable list reuses the dialog, the row menu
  and the form hook.
- **Worse / accepted cost:** `error` red has a second meaning on signed amounts (the sign keeps it readable).

## How it is checked

Dialog and form tests in each feature (for example `NoteDialog.test.tsx`: a 409 reloads the form); the frontend audit
checklist (pending lock, key per attempt).

## Revisit when

- Offline edits need merging instead of refusing (then a conflict screen).

## History

| Date | Change |
| --- | --- |
| 2026-11-26 | Accepted (texts were Russian then; Ukrainian since ADR-0067). Was web ADR 0007. |
| 2026-11-26 | Invalidation amended by ADR-0048. |
| 2026-12-01 | Rewritten in the full ADR template; renumbered. |
