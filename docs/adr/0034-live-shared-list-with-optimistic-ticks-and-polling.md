# ADR-0034: The shopping list is live through optimistic ticks and 20-second polling

| | |
| --- | --- |
| **Status** | Accepted; the «хто я» part is superseded by [Web design decisions](../architecture/web.md#pages-start-on-the-signed-in-person-switching-by-hand-stays) |
| **Date** | 2026-11-26 |
| **Decided by** | the owner |
| **Area** | web · Shopping section, server state |
| **Related** | [ADR-0023](0023-shopping-module-model.md), [ADR-0032](0032-editing-in-dialogs-with-idempotency-and-versions.md), [ADR-0048](0048-offline-cache-and-queued-writes.md), quality targets OFF1, COST1 |

## Context

The shopping list replaces a sheet the family members edit at the same time, often in a shop with a weak signal: one
adds bread at home while the other ticks milk at the till. A tap must feel instant, and the other person's changes must
show within seconds. The list has tens of rows. There was no sign-in yet, but every item records who added and bought
it.

## Decision drivers

1. **Instant tap** even on a weak signal (OFF1).
2. **The other phone sees changes within seconds.**
3. **COST1** — no paid real-time service; the API sleeps on F1.
4. **Two ticks never fight** — the status write is a target value.

## Options considered

| Option | Cost | Meets the drivers | Main risk |
| --- | --- | --- | --- |
| **A. Optimistic tick + polling every 20 s while visible, on focus and after writes** | 0 ₴, ≤ 3 requests a minute per open phone | 1 ✅ 2 ✅ (≤ 20 s) 3 ✅ 4 ✅ | up to 20 s delay |
| B. WebSockets / SignalR in the API | 0 ₴, but F1 limits connections and sleeps | 1 ✅ 2 ✅ 3 ⚠️ 4 ✅ | sockets drop when the app sleeps |
| C. Azure SignalR Service / Web PubSub | free tier 20 connections, then paid | 1 ✅ 2 ✅ 3 ⚠️ 4 ✅ | another service to run |
| D. Reload only on focus | 0 ₴ | 1 ✅ 2 ❌ 3 ✅ 4 ✅ | stale list in the shop |

## Decision

**Option A.**

- A tick changes the cached list at once (`withStatus`), the request follows; a failure restores the snapshot and says
  why; the list reloads after the last pending tick. The status write is idempotent on the server, so the checkbox is
  never locked.
- The open section reloads every 20 s while the tab is visible (`refetchIntervalInBackground: false`), on focus and after
  each write; polling pauses while a tick is pending so a reload cannot undo it.
- Other writes follow [ADR-0032](0032-editing-in-dialogs-with-idempotency-and-versions.md); «Скасувати» after an add
  deletes the created rows with their versions.
- (Superseded) «Хто я» per device in `localStorage`, sent as `addedBy`/`by`; since
  [Web design decisions](../architecture/web.md#pages-start-on-the-signed-in-person-switching-by-hand-stays) the signed-in member is used.

## Consequences

- **Better:** a change by the other person shows within 20 s, or at once when the app comes back.
- **Worse / accepted cost:** up to three requests a minute per open phone (nothing while hidden); the last tick wins, as
  in the sheet.

## How it is checked

Shopping feature tests for the optimistic tick, rollback and the paused polling.

## Revisit when

- More than a few people use the list at once, or the API moves to a host where sockets stay open.

## History

| Date | Change |
| --- | --- |
| 2026-11-26 | Accepted. Was web ADR 0012. |
| 2026-11-27 | «Хто я» part superseded by web design decisions. |
| 2026-12-01 | Rewritten in the full ADR template; renumbered. |
