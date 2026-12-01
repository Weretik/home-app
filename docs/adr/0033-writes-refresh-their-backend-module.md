# ADR-0033: A write refreshes every query of its backend module

| | |
| --- | --- |
| **Status** | Accepted; amends the invalidation bullet of [ADR-0032](0032-editing-in-dialogs-with-idempotency-and-versions.md) |
| **Date** | 2026-11-26 |
| **Decided by** | the owner |
| **Area** | web · server state |
| **Related** | [ADR-0030](0030-feature-folders-checked-in-ci.md), [Web design decisions](../architecture/web.md#the-home-page-shows-one-section-summary-at-a-time-picked-from-a-registry), [ADR-0048](0048-offline-cache-and-queued-writes.md) |

## Context

The Expenses module is shown by two features: `expenses` (where writes happen) and `home` (the summary). Features never
import each other, so a write in `expenses` did not know the summary's query key: it invalidated only its own kind, and
the summary could show old figures for up to `staleTime` (30 s) after an edit (web SDD 001 GAP-W01, 003 GAP-W07,
004 GAP-W10). Settings and «Записати як витрату» were squeezed into a generic writer with a create and a delete that
always failed (GAP-W08).

## Decision drivers

1. **Never stale after my own write**, in any feature.
2. **Feature isolation** stays.
3. **Writes typed by what the API offers.**

## Options considered

| Option | Meets the drivers | Main risk |
| --- | --- | --- |
| **A. One query-key prefix per backend module (`moduleKeys`); every write invalidates the whole prefix** | 1 ✅ 2 ✅ 3 ✅ (with typed hooks) | one or two extra small requests per write |
| B. Each write lists the exact keys it affects | 1 ⚠️ 2 ❌ (needs other features' keys) 3 ✅ | a forgotten key |
| C. `staleTime: 0` everywhere | 1 ✅ 2 ✅ 3 ⚠️ | refetch on every focus, more requests on a phone |

## Decision

**Option A.**

- `src/platform/client/query-client.ts` holds one prefix per backend module (`moduleKeys.expenses = ['expenses']`);
  every read starts its key with it, in whichever feature it lives.
- Every successful write invalidates the whole prefix; a stale entry (404, `changed_meanwhile`) does the same.
  TanStack Query refetches only queries on screen; the rest are marked stale.
- Writes are typed: `useSave` (create with `Idempotency-Key` or change with `If-Match`), `useRemove`, `useChange`.
- Tests hold the contract on both sides (every write marks lists, budget, plans and summary stale; the summary key is
  under the prefix).

## Consequences

- **Better:** the summary, budget and lists never show figures older than the last write in this browser.
- **Worse / accepted cost:** one or two extra small requests per write; another browser sees the change only after its
  own `staleTime` or a reload.

## How it is checked

`write-hooks-api.test.tsx`, `summary-api.test.tsx`, and the same tests in every feature's `*-api` (for example
`gift-writes-api.ts`, `notes-api.ts`).

## Revisit when

- Another device must see changes live (then a push channel and a new ADR; the shopping list uses polling,
  [ADR-0034](0034-live-shared-list-with-optimistic-ticks-and-polling.md)).

## History

| Date | Change |
| --- | --- |
| 2026-11-26 | Accepted. Was web ADR 0009. |
| 2026-12-01 | Rewritten in the full ADR template; renumbered. |
