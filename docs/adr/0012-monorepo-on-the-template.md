# ADR-0012: One repository with an API half and a web half, built on fullstack-modular-template

| | |
| --- | --- |
| **Status** | Accepted |
| **Date** | 2026-11-26 |
| **Decided by** | the owner |
| **Area** | repository · structure |
| **Related** | [ADR-0001](0001-modular-monolith.md), [ADR-0027](0027-single-vite-app-without-nx.md), [ADR-0052](0052-one-documentation-folder.md), quality targets MOD1, MOD3 |

## Context

The site replaces several Google Sheets and Apps Script Telegram bots (budget, shopping list, to-dos, gift wishlist)
and will keep growing a section at a time. The owner already has
[fullstack-modular-template](https://github.com/Weretik/fullstack-modular-template): a .NET modular monolith with a
React front end that his work projects follow, with skills and checklists built around it. A first version of this
repository simplified it (one API project, no layers); growth would then have meant a rewrite.

## Decision drivers

1. **MOD1** — a new section in one evening by a known recipe.
2. **Same tools as at work** — the owner's skills, checklists and audits apply unchanged.
3. **One place** — API, web and docs change together in one pull request when a feature needs both.
4. **Independent deploys** — a web-only change does not redeploy the API.

## Options considered

| Option | Effort to build | Meets the drivers | Main risk |
| --- | --- | --- | --- |
| **A. One repository, `api/` and `web/` from the template, linked only by the OpenAPI document, a workflow per half with path filters** | template copy, one evening | 1 ✅ 2 ✅ 3 ✅ 4 ✅ | more structure than a small site needs today |
| B. Two repositories (API, web) | as A, plus contract sync between repos | 1 ✅ 2 ✅ 3 ❌ 4 ✅ | a feature needs two pull requests and a sync step |
| C. Keep the simplified one-project API | none | 1 ❌ 2 ❌ 3 ✅ 4 ✅ | a rewrite when the third section arrives |
| D. A full-stack framework (Next.js API routes) | rewrite | 1 ⚠️ 2 ❌ 3 ✅ 4 ❌ | different stack from the owner's work |

## Decision

**Option A.**

- `api/` keeps the template's backend structure: `BuildingBlocks`, `Host.Api`, modules of five projects, Mediator
  with a validation pipeline, `Result` errors, outbox, a schema per module, architecture tests.
- `web/` keeps the template's front-end structure (`app`, `platform`, `features`, a client generated from OpenAPI,
  React Query, Material UI) as one Vite app without Nx ([ADR-0027](0027-single-vite-app-without-nx.md)).
- The halves know nothing about each other except `docs/contracts/openapi.json`.
- Each half has its own workflow with path filters (`.github/workflows/api.yml`, `web.yml`).
- All documentation lives in the root `docs/` ([ADR-0052](0052-one-documentation-folder.md)).

## Consequences

- **Better:** the same rules and tools as in the template and the work projects; a feature lands in one pull request.
- **Worse / accepted cost:** a new area costs five projects and a migration; more structure than the current size needs.

## How it is checked

The architecture tests of both halves; the path filters in the workflows; `SolutionLayoutTests`.

## Revisit when

- Another app (mobile, MCP server as a separate deployable) needs the same contract: it joins this repository as a
  third half rather than a new repository.

## History

| Date | Change |
| --- | --- |
| 2026-11-26 | Accepted. Was repository ADR 0001. |
| 2026-12-01 | Rewritten in the full ADR template; renumbered into the single series. |
