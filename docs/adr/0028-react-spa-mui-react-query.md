# ADR-0028: A React single-page app with Material UI and TanStack Query, never indexed

| | |
| --- | --- |
| **Status** | Accepted |
| **Date** | 2026-11-26 |
| **Decided by** | the owner |
| **Area** | web · framework, state |
| **Related** | [ADR-0013](0013-azure-free-hosting.md), [ADR-0027](0027-single-vite-app-without-nx.md), [ADR-0048](0048-offline-cache-and-queued-writes.md), quality targets COST1, OFF1 |

## Context

The app is used by the family, signed in, mostly on phones. It needs lists, forms and dialogs, not server rendering or
search engines. It is hosted as static files for free ([ADR-0013](0013-azure-free-hosting.md)) and must later work
offline. The owner's admin apps at work use React, Material UI and React Query.

## Decision drivers

1. **COST1** — static hosting, no server runtime.
2. **Server state handled for us** — caching, refetching, invalidation, later persistence offline (OFF1).
3. **Ready components** for forms, dialogs and lists, light and dark.
4. **Same stack as the owner's work.**

## Options considered

| Option | Meets the drivers | Main risk |
| --- | --- | --- |
| **A. React SPA (Vite), Material UI, TanStack Query for server state, React Router** | 1 ✅ 2 ✅ 3 ✅ 4 ✅ | bundle size of MUI |
| B. Next.js with server rendering | 1 ❌ 2 ✅ 3 ✅ 4 ⚠️ | a server runtime for a private app |
| C. React with hand-written fetch state (`useEffect` + context) | 1 ✅ 2 ❌ 3 ✅ 4 ❌ | cache and retry bugs |
| D. Another UI kit (Mantine, shadcn/ui + Tailwind) | 1 ✅ 2 ✅ 3 ✅ 4 ❌ | different from the owner's work |

## Decision

**Option A.** A React 19 single-page app built with Vite, Material UI for components and theme, TanStack Query for
server state, React Router for pages. It sends `noindex` in its HTML and disallows everything in `robots.txt`. It is
static files on Azure Static Web Apps and calls the API by its full address (`VITE_API_URL`); the API allows the app's
origin through CORS.

## Consequences

- **Better:** simple static hosting; server data cached, refetched and invalidated by TanStack Query; the query cache
  could later be persisted for offline use ([ADR-0048](0048-offline-cache-and-queued-writes.md)).
- **Worse / accepted cost:** the API origin is baked in at build time; MUI adds bundle weight (icons are imported one by
  one).

## How it is checked

`index.html` and `public/robots.txt`; the web workflow builds and deploys static files only.

## Revisit when

- A public, indexed page is needed (that page goes to a separate Next.js app, not into this one).

## History

| Date | Change |
| --- | --- |
| 2026-11-26 | Accepted. Was web ADR 0002. |
| 2026-12-01 | Rewritten in the full ADR template; renumbered. |
