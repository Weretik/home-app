# ADR-0030: Feature folders with boundaries checked in CI by our own script

| | |
| --- | --- |
| **Status** | Accepted; extended by [ADR-0021](0021-every-rule-checked-by-a-test.md) |
| **Date** | 2026-11-26 |
| **Decided by** | the owner |
| **Area** | web · structure |
| **Related** | [ADR-0010](0010-folder-rules-enforced-by-tests.md), [ADR-0027](0027-single-vite-app-without-nx.md), [rules/web.md](../rules/web.md), quality targets MOD2, MOD3 |

## Context

Without Nx there are no module boundary lint rules, but the app should keep the template's shape: one folder per
feature, wiring separate from screens, the API reached through one client. Features must not import each other, or one
section's change breaks another.

## Decision drivers

1. **MOD2** — a broken boundary is red in CI.
2. **MOD3** — every feature looks the same.
3. **No extra framework** — a small script.

## Options considered

| Option | Effort | Meets the drivers | Main risk |
| --- | --- | --- | --- |
| **A. `tools/architecture` (Node script) run by `npm run architecture:structure` in CI + ESLint rule for `fetch`** | ~0.5 day | 1 ✅ 2 ✅ 3 ✅ | own code to maintain |
| B. `eslint-plugin-boundaries` / `dependency-cruiser` | ~2 h config | 1 ✅ 2 ⚠️ (no folder-size rules) 3 ⚠️ | config spread over plugins |
| C. Rules in docs only | none | 1 ❌ 2 ⚠️ 3 ✅ | erode |

## Decision

**Option A.** `tools/architecture/*.mjs` (entry `tools/check-structure.mjs`) runs in CI and fails when:

- a folder breaks the folder rules (at most six production files, no one-file, empty or wrapper folders, files and
  subfolders not mixed);
- a feature imports another feature;
- anything other than `src/platform/` and a feature's `*-api.ts` imports the API client.

ESLint forbids the global `fetch` outside `src/api-client/`. Something two features need moves to `platform/` (wiring)
or a named shared UI folder, never to a dump folder.

## Consequences

- **Better:** the rules in [rules/web.md](../rules/web.md) are enforced, not only written.
- **Worse / accepted cost:** the script is ours to maintain; it has its own tests (`rules.test.mjs`).

## How it is checked

`npm run architecture:structure` in `.github/workflows/web.yml`; `tools/architecture/rules.test.mjs`.

## Revisit when

- The app moves to an Nx workspace (then Nx boundary tags replace the import rules).

## History

| Date | Change |
| --- | --- |
| 2026-11-26 | Accepted. Was web ADR 0004. |
| 2026-11-26 | Extended by ADR-0021 (every rule has a check). |
| 2026-12-01 | Rewritten in the full ADR template; renumbered. |
