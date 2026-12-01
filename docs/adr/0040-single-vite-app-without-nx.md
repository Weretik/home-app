# ADR-0040: The web app is one Vite React app, without an Nx workspace

| | |
| --- | --- |
| **Status** | Accepted |
| **Date** | 2026-11-26 |
| **Decided by** | the owner |
| **Area** | web · structure, tooling |
| **Related** | [ADR-0012](0012-monorepo-on-the-template.md), [ADR-0041](0041-react-spa-mui-react-query.md), [ADR-0043](0043-feature-folders-checked-in-ci.md), quality target MOD1 |

## Context

The template's front end is an Nx workspace with two apps (a Next.js storefront and a React admin) and a shared API
client library. This project has one app for the family, signed in, with no public pages. Nx brings a project graph,
generators, caching and its own configuration files, which earn their keep with several apps and libraries.

## Decision drivers

1. **Few tools** — one developer, one app.
2. **Same inner structure as the template** — skills and checklists apply.
3. **Easy way back** to the template's workspace if a second app appears.

## Options considered

| Option | Effort | Meets the drivers | Main risk |
| --- | --- | --- | --- |
| **A. One Vite app in `web/`, the template's `app/`, `platform/`, `features/` inside, `src/api-client/` in place of `libs/api-client`, plain npm scripts** | lowest | 1 ✅ 2 ✅ 3 ✅ | no affected-project graph |
| B. The template's Nx workspace with one app | +Nx config, generators | 1 ❌ 2 ✅ 3 ✅ | tooling with nothing to coordinate |
| C. Next.js app | rewrite of the structure | 1 ⚠️ 2 ❌ 3 ❌ | server runtime for a private app |

## Decision

**Option A.** One Vite React app in `web/` with the template's structure inside: `src/app/`, `src/platform/`,
`src/features/`, and `src/api-client/` (the template's `libs/api-client`, unchanged in role). Plain npm scripts
(`dev`, `build`, `test`, `typecheck`, `lint`, `architecture:structure`, `contracts:generate`) replace Nx targets.
Boundaries Nx would lint are checked by our own script ([ADR-0043](0043-feature-folders-checked-in-ci.md)).

## Consequences

- **Better:** fewer tools and configuration files; `npm run build` makes a static `dist/` (about 1.4 MB of assets with
  fonts) for any host.
- **Worse / accepted cost:** no affected-project graph or Nx boundary lint, replaced by `tools/architecture`.
- **Way back:** if a second app appears, move to the template's workspace; `src/api-client/` becomes `libs/api-client`.

## How it is checked

`npm run architecture:structure` in the web workflow.

## Revisit when

- A second web app (a public page, an admin) or a shared library is needed.

## History

| Date | Change |
| --- | --- |
| 2026-11-26 | Accepted. Was web ADR 0001. |
| 2026-12-01 | Rewritten in the full ADR template; renumbered into the single series. |
