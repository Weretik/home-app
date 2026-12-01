# ADR-0074: A service worker precaches the app and waits for «Оновити»

| | |
| --- | --- |
| **Status** | Accepted |
| **Date** | 2026-11-27 |
| **Decided by** | the owner |
| **Area** | web · PWA, offline, push |
| **Related** | [web SDD platform/003](../specs/web/platform/003-pwa-offline/README.md), [api notifications/002](../specs/backend/notifications/002-web-push/README.md), [ADR-0075](0075-offline-cache-and-queued-writes.md), [ADR-0063](0063-web-push-next-to-telegram.md), quality target OFF1 |

## Context

«Дім» is opened from the home screen of two phones many times a day, often in a shop with a weak network. Without a
service worker every start waits for the network, a start with no network shows the browser's error page, and the push
messages of the family bot cannot be shown. A new deploy must reach the phones, but a page that reloads on its own
loses a half-filled form.

## Decision drivers

1. **OFF1** — the app opens with no network.
2. **Push messages are shown** ([ADR-0063](0063-web-push-next-to-telegram.md)).
3. **A deploy reaches the phones** within an hour or at the next start.
4. **Nothing reloads on its own** while a form is open.

## Options considered

| Option | Effort | Meets the drivers | Main risk |
| --- | --- | --- | --- |
| **A. `vite-plugin-pwa` with our own worker (`injectManifest`), update on «Оновити»** | ~1 day | 1 ✅ 2 ✅ 3 ✅ 4 ✅ | a member who never taps keeps the old version |
| B. `vite-plugin-pwa` with a generated worker (`generateSW`), auto update | ~3 h | 1 ✅ 2 ❌ (no push handler) 3 ✅ 4 ❌ | a form lost on reload |
| C. A hand-written worker without Workbox | ~2 days | 1 ✅ 2 ✅ 3 ✅ 4 ✅ | cache versioning written by hand |
| D. No service worker | none | 1 ❌ 2 ❌ 3 ✅ 4 ✅ | — |

## Decision

**Option A.**

- `strategies: 'injectManifest'`: our own `src/app/service-worker/service-worker.ts` (built to `/service-worker.js`)
  with the Workbox precache manifest injected at build time. It precaches the built app (HTML, JS, CSS, fonts, icons,
  the manifest), cleans outdated caches, and answers every navigation with the cached `index.html`, so client routes
  open offline. API calls go to another origin and are never cached by the worker; data offline is
  [ADR-0075](0075-offline-cache-and-queued-writes.md).
- `registerType: 'prompt'`, `injectRegister: false`: the app registers the worker through `virtual:pwa-register/react`
  (`src/app/pwa/use-app-update.ts`) and checks for a new deploy every hour. A waiting version shows «Доступна нова
  версія · Оновити»; the tap sends `SKIP_WAITING` and reloads.
- `manifest: false`: the hand-written `public/site.webmanifest` stays the manifest.
- The worker shows the API's push messages (`{ title, body, url, tag }`; a malformed payload as a generic «Дім»), and a
  tap focuses an open window and navigates it to the message's page (same origin only, else `/`). The payload and
  click rules are pure (`push-notification.ts`) and unit-tested.
- The worker has its own TypeScript project (`tsconfig.sw.json`); `npm run typecheck` checks both.
- Static Web Apps serves `/service-worker.js`, `/index.html` and `/site.webmanifest` with `Cache-Control: no-cache`
  and keeps them out of the SPA fallback.

## Consequences

- **Better:** every start from the home screen opens at once, also with no network.
- **Worse / accepted cost:** a member who never taps «Оновити» keeps the old version until all its windows close; the
  precache holds the whole bundle (about 1 MB plus fonts), so `maximumFileSizeToCacheInBytes` is 4 MB to avoid
  silently leaving a growing bundle out.
- `npm run dev` registers nothing; the worker is tried with `npm run build && npm run preview`.

## How it is checked

Unit tests of `push-notification.ts` and `use-app-update.ts`; `npm run typecheck` of the worker project; a build checked
offline in Chromium.

## Revisit when

- The bundle passes 4 MB, or an API change must reach every phone at once (then a forced update).

## History

| Date | Change |
| --- | --- |
| 2026-11-27 | Accepted. Was web ADR 0021. |
| 2026-12-01 | Rewritten in the full ADR template; renumbered. |
