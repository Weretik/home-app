# ADR-0048: The query cache is kept in IndexedDB; a few writes wait for the network

| | |
| --- | --- |
| **Status** | Accepted; amended 2026-11-28 (adding an expense is queued) |
| **Date** | 2026-11-27 |
| **Decided by** | the owner (the conflict rule with both family members) |
| **Area** | web · offline, data |
| **Related** | [web SDD platform/003](../specs/web/platform/003-pwa-offline/README.md), [web SDD expenses/007](../specs/web/expenses/007-offline-expense-add/README.md), [ADR-0047](0047-service-worker-with-update-prompt.md), [ADR-0033](0033-writes-refresh-their-backend-module.md), [Web design decisions](../architecture/web.md#to-dos-are-a-list-grouped-by-day-with-quick-add-an-optimistic-done-tick-and-steps-saved-at-once), [ADR-0034](0034-live-shared-list-with-optimistic-ticks-and-polling.md), [ADR-0046](0046-sign-in-gate-with-google-button-and-bearer-token.md), quality targets OFF1, OFF2 |

## Context

The shopping list is used in shops, the to-dos on the go. With no network the app showed empty pages and every tick
failed. The family members agreed on the conflict rule: the last write wins, and a record deleted meanwhile stays
deleted.

## Decision drivers

1. **OFF1** — 100 % of the shopping and to-do screens work offline.
2. **OFF2** — an expense recorded offline is sent within 1 minute after the network is back, exactly once.
3. **No double writes** — creates keep their `Idempotency-Key`.
4. **One mechanism** — a new offline write needs no new storage or replay code.
5. **No English or browser texts** on screen.

## Options considered

| Option | Effort | Meets the drivers | Main risk |
| --- | --- | --- | --- |
| **A. Persist React Query's cache and paused mutations in IndexedDB; queued writes as serialisable requests; last write wins** | ~2 days | 1 ✅ 2 ✅ 3 ✅ 4 ✅ 5 ✅ | a queued write overwrites the partner's change (agreed) |
| B. A local database with sync (RxDB, PouchDB) | ~1–2 weeks | 1 ✅ 2 ✅ 3 ✅ 4 ✅ 5 ✅ | a second data model next to the API |
| C. Background Sync in the service worker | ~3 days | 1 ⚠️ 2 ⚠️ (Chrome only) 3 ✅ 4 ⚠️ | the session token in the worker |
| D. Read-only cache, no offline writes | ~1 day | 1 ❌ 2 ❌ 3 ✅ 4 ✅ 5 ✅ | ticks fail in the shop |

## Decision

**Option A.**

- **Offline data.** `PersistQueryClientProvider` with an IndexedDB persister (`idb-keyval`, database `home-cache`)
  keeps every query that has data (also one whose last refresh failed) and paused queued writes for 7 days. The
  `buster` is a hash of `src/api-client/generated/api.ts`, so a new contract drops data of an old shape. Without
  IndexedDB nothing is kept. A session change clears the in-memory cache ([ADR-0046](0046-sign-in-gate-with-google-button-and-bearer-token.md))
  and removes the kept one.
- **Queued writes.** A serialisable request `{ method, path, body?, headers?, module, label, refetch? }` sent through
  the one API client (`src/platform/offline/queued-write-api.ts`), under the key `['queued-write', …]` with
  `networkMode: 'online'`: it pauses offline, is kept with the cache and resumes after a restart through mutation
  defaults. Features call `useQueuedWrite(toRequest, options)` and keep their optimistic `onMutate`/`onError`.
- **Which writes.** Ticking and adding shopping items, «Прибрати куплене», moving a task, the quick add of a task, and
  adding an expense (since 2026-11-28, shown under «Очікують мережі»). Other dialog writes stay plain mutations with
  `networkMode: 'always'`, so offline they fail at once with the feature's message.
- **Conflicts: last write wins.** `2xx` is done; `404`/`410` counts as done; `409`/`412` with `refetch` reads the
  record and sends once more with `If-Match` set to its `version`; any other `4xx` drops the write; a network failure
  retries with backoff (a `5xx` three times).
- **A request without an answer.** `apiCall` turns `TypeError: Failed to fetch` into a `NetworkError` with a Ukrainian
  message and counts the app offline (`src/platform/client/connectivity.ts`); reads keep their data and pause; after
  15 s the app counts itself online again (the browser's `online` event ends it at once).
- **Everything kept, synced.** Once the member is known, the app loads every main page's default data
  (`app/pwa/offline-data.ts`) with the pages' own query options, again when the network is back, when the app is shown
  and every 5 minutes (`platform/offline/cache/offline-sync.ts`); data younger than a minute is not asked again.
- **No data kept yet.** A page with nothing kept and no network shows `OfflineNotice`.
- **No English.** `ApiError` keeps the API's message only when it is Ukrainian; otherwise a Ukrainian text by status.
- **Status.** The top bar shows «Офлайн» and «Очікує: N»; a refused queued write shows «Не вдалося зберегти: <label>».

## Consequences

- **Better:** every main page shows its data offline, opened before or not (checked on a build in Chromium on all 20
  pages, with the API unreachable and with the device offline); a new queued write needs only a `toRequest` and a label.
- **Worse / accepted cost:** a queued write overwrites a change the partner made meanwhile (agreed); a stale write is
  resent only once, so two devices cannot loop; the sync asks about 30 small reads at start and every 5 minutes; a write
  in flight while the app is closed (not paused) is not kept, and the idempotent APIs make a manual repeat safe.
- Amended 2026-11-27 after the first test on a phone: a failed poll had dropped the shopping list from the kept cache
  and the page showed «Failed to fetch»; hence «every query that has data» and «a request without an answer».

## How it is checked

Unit tests of the persister, `queued-write-api.ts`, `connectivity.ts` and the conflict rules; feature tests of the
queued writes; the offline check on a phone for OFF1 and OFF2.

## Revisit when

- Edits of the same record by both members at once become common, or more than a third of the writes need to work
  offline (then option B).

## History

| Date | Change |
| --- | --- |
| 2026-11-27 | Accepted. Was web ADR 0022. |
| 2026-11-27 | Amended after the first phone test. |
| 2026-11-28 | Adding an expense became a queued write (SDD expenses/007). |
| 2026-12-01 | Rewritten in the full ADR template; renumbered. |
