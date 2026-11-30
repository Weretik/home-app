# 0009. All documentation in one root folder

**Status:** accepted, 2026-11-30

## Context

The template keeps documentation next to each half: `api/docs` and `web/docs`, plus a root `docs/` for repository-wide
records. Reading the project meant knowing which half a topic lived in, and the architecture analysis (review,
decisions, fixes, case study) was spread over `docs/reviews`, ADRs in two halves and pull requests. The owner asked
for one documentation folder and for the analysis to be readable on its own.

## Decision

- All documentation lives in the root `docs/`, sorted by kind, not by half: `architecture/`, `rules/`,
  `decisions/{repository,backend,web}/`, `modules/`, `specs/{backend,web}/`, `contracts/`, `audits/`, `deploy.md`.
  [docs/README.md](../../README.md) is the map.
- The ADR series keep their numbers, so every existing reference to "ADR 0037" or "web ADR 0022" still means the same
  record.
- The architecture analysis has its own folder, [docs/architecture-review](../../architecture-review/README.md): the
  method, the review before, the fixes, the review after and the case study.
- `api/README.md` and `web/README.md` stay next to the code as the entry points of each half.
- The OpenAPI document moves to `docs/contracts/openapi.json`; the API build writes it there and the web client is
  generated from it.

## Consequences

- One place to look; the halves' docs are side by side (`rules/backend.md`, `rules/web.md`).
- A deviation from fullstack-modular-template, which keeps `api/docs` and `web/docs`.
- The API workflow also runs when backend docs, decisions, module pages or the contract change, because the
  architecture tests check them.
- Old paths (`api/docs/...`, `web/docs/...`) in past audits and specs are history and are not rewritten.
