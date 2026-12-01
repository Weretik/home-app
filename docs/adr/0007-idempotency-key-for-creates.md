# ADR-0007: Creates that must not happen twice take an `Idempotency-Key`

| | |
| --- | --- |
| **Status** | Accepted |
| **Date** | 2026-11-16 |
| **Decided by** | the owner |
| **Area** | backend · API, data |
| **Related** | [ADR-0020](0020-row-version-via-xmin-for-edits.md), [ADR-0046](0046-editing-in-dialogs-with-idempotency-and-versions.md), [ADR-0075](0075-offline-cache-and-queued-writes.md), quality target OFF2 |

## Context

Phones lose the network in a shop, browsers double-submit, and a person taps «Зберегти» again when nothing seems to
happen. The offline queue ([ADR-0075](0075-offline-cache-and-queued-writes.md)) resends a write when the network comes
back, and it cannot know whether the first attempt reached the server. A repeated create must not record the same
expense, note or gift twice.

## Decision drivers

1. **OFF2** — an expense recorded offline is sent exactly once.
2. **Safe retries** — the client may resend any create without asking the person.
3. **Clear answers** — a repeat returns the first result; a reused key with other data is an error, not a silent
   overwrite.
4. **Race safe** — two copies arriving at the same moment create one row.

## Options considered

| Option | Effort | Meets the drivers | Main risk |
| --- | --- | --- | --- |
| **A. `Idempotency-Key` header saved with the row under a unique index, with a request fingerprint** | one column + a small helper per module | 1 ✅ 2 ✅ 3 ✅ 4 ✅ | one more column per table |
| B. Client-generated ids (the client sends the new id; a repeat hits the primary key) | small | 1 ✅ 2 ✅ 3 ⚠️ 4 ✅ | ids come from the client; a reused id with other data is hard to tell apart |
| C. Disable the button while saving | none on the server | 1 ❌ 2 ❌ 3 ❌ 4 ❌ | does nothing for network retries |
| D. A separate idempotency table for all requests | medium | 1 ✅ 2 ✅ 3 ✅ 4 ⚠️ | a second write per request, a cleanup job |

## Decision

**Option A.** Creates take an `Idempotency-Key` header (a UUID the client makes per attempt and reuses on retry).
The handler saves the key and a fingerprint of the request with the new row, in the same transaction, under a unique
index. A repeat with the same key and data returns the first result; the same key with different data answers 409; a
racing duplicate hits the unique index and is answered like a repeat. The repeat rules live in each module's
`Application/Idempotency` (`IdempotentCreates`, `CreateRequest`).

The client side still locks the button while a save is pending ([ADR-0046](0046-editing-in-dialogs-with-idempotency-and-versions.md)).

## Consequences

- **Better:** retries are safe end to end, including the offline queue.
- **Worse / accepted cost:** one indexed column per table that accepts keys; every new create endpoint must declare the
  header.

## How it is checked

`OpenApiDocumentTests.Every_Create_TakesAnIdempotencyKey_AndEvery_Edit_TheVersion` (with a short list of exceptions,
each with a reason), and integration tests that send the same key twice and a racing pair.

## Revisit when

- A create must stay unique for a business reason (for example one per day), which a unique business key expresses
  better than a request key.

## History

| Date | Change |
| --- | --- |
| 2026-11-16 | Accepted (from the template, orders as the example). Was backend ADR 0007. |
| 2026-12-01 | Rewritten in the full ADR template for this project; renumbered. |
