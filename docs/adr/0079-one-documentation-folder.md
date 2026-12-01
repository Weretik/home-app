# ADR-0079: All documentation in one root folder

| | |
| --- | --- |
| **Status** | Accepted; the ADR layout part is amended by [ADR-0080](0080-one-adr-series-in-the-full-template.md) |
| **Date** | 2026-11-30 |
| **Decided by** | the owner |
| **Area** | repository · documentation |
| **Related** | [docs/README.md](../README.md), [ADR-0012](0012-monorepo-on-the-template.md), [architecture review](../architecture-review/README.md), quality target MOD3 |

## Context

The template keeps documentation next to each half: `api/docs` and `web/docs`, plus a root `docs/` for repository-wide
records. Reading the project meant knowing which half a topic lived in, and the architecture analysis (review,
decisions, fixes, case study) was spread over `docs/reviews`, ADRs in two halves and pull requests. The owner asked for
one documentation folder and for the analysis to be readable on its own.

## Decision drivers

1. **MOD3** — any document is at most 2 steps from one map.
2. **The analysis reads on its own**, as a case study.
3. **Existing references keep working.**
4. **The halves keep their entry points** next to the code.

## Options considered

| Option | Effort | Meets the drivers | Main risk |
| --- | --- | --- | --- |
| **A. Everything in the root `docs/`, sorted by kind; `api/README.md` and `web/README.md` stay** | ~4 h | 1 ✅ 2 ✅ 3 ✅ 4 ✅ | a deviation from the template |
| B. Keep the template's split, add a root index | ~1 h | 1 ⚠️ 2 ❌ 3 ✅ 4 ✅ | the analysis stays spread out |
| C. Keep as is | none | 1 ❌ 2 ❌ 3 ✅ 4 ✅ | — |

## Decision

**Option A.**

- All documentation lives in the root `docs/`, sorted by kind, not by half: `architecture/`, `rules/`, `adr/`,
  `modules/`, `specs/{backend,web}/`, `contracts/`, `audits/`, `deploy.md`. [docs/README.md](../README.md) is the map.
- The architecture analysis has its own folder, [docs/architecture-review](../architecture-review/README.md): the
  method, the review before, the fixes, the review after and the case study.
- `api/README.md` and `web/README.md` stay next to the code as the entry points of each half.
- The OpenAPI document moves to `docs/contracts/openapi.json`; the API build writes it there and the web client is
  generated from it.

## Consequences

- **Better:** one place to look; the halves' docs are side by side (`rules/backend.md`, `rules/web.md`).
- **Worse / accepted cost:** a deviation from fullstack-modular-template, which keeps `api/docs` and `web/docs`; the
  API workflow also runs when backend docs, decisions, module pages or the contract change, because the architecture
  tests check them.
- Old paths (`api/docs/...`, `web/docs/...`) in past audits and specs are history and are not rewritten.

## How it is checked

`DocumentationIndexTests` (every ADR and module page is on its index), the contract path test in
`IdentityProtectionApiTests`, and the documentation link check.

## Revisit when

- The template itself moves to one documentation folder (then this is no longer a deviation), or a half is split into
  its own repository.

## History

| Date | Change |
| --- | --- |
| 2026-11-30 | Accepted (#62). Was repository ADR 0009; the three ADR series kept their numbers then. |
| 2026-12-01 | Rewritten in the full ADR template; renumbered; the ADRs moved to one series in `docs/adr/` (ADR-0080). |
