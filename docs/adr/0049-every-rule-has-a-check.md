# ADR-0049: Every web rule has an automated check, or a written reason why it is review only

| | |
| --- | --- |
| **Status** | Accepted; extends [ADR-0043](0043-feature-folders-checked-in-ci.md) |
| **Date** | 2026-11-26 |
| **Decided by** | the owner |
| **Area** | web · rules, CI |
| **Related** | [ADR-0032](0032-every-rule-checked-by-a-test.md) (backend), [rules/web.md](../rules/web.md), quality target MOD2 |

## Context

[ADR-0043](0043-feature-folders-checked-in-ci.md) put folder rules, feature isolation and the API client boundary into
a script. Other rules were only in prose: one component per file, file naming, import direction between `app/`,
`features/`, `platform/` and `api-client/`, no empty or wrapper folders, no dump file names, no literal colours, never
indexed, tests next to logic. The audit of 2026-11-26 found code that broke some of them unnoticed, and the owner asked
for every rule to be controlled by tests.

## Decision drivers

1. **MOD2** — a broken rule fails CI with a line naming the file and the fix.
2. **A check that stops working fails its own tests.**
3. **Honest about limits** — judgement rules are named as review only.

## Options considered

| Option | Effort | Meets the drivers | Main risk |
| --- | --- | --- | --- |
| **A. Split the structure script by kind (`tools/architecture/`), a breaking and a clean tree per rule in `rules.test.mjs`, a rule → check table in `rules/web.md`** | ~1 day | 1 ✅ 2 ✅ 3 ✅ | regex-based reading of source |
| B. ESLint custom rules for everything | ~3 days | 1 ✅ 2 ✅ 3 ✅ | heavy for folder-level rules |
| C. Review only | none | 1 ❌ 2 ❌ 3 ⚠️ | drift |

## Decision

**Option A.**

- [rules/web.md](../rules/web.md) ends with a table: every rule and its check, or "review only" with the reason. A new
  rule is added with its check or its reason.
- The check is split into `tools/architecture/` (`folder-rules.mjs`, `file-rules.mjs`, `import-rules.mjs`,
  `app-rules.mjs`, listed in `rules.mjs`); `tools/check-structure.mjs` runs them as `npm run architecture:structure`.
- `tools/architecture/rules.test.mjs` (run by `npm test`) gives each rule a breaking and a clean tree.
- Package-level rules stay in ESLint: `no-restricted-globals` for `fetch`, `no-restricted-imports` for `axios` and for
  `openapi-fetch` outside `src/api-client`.

## Consequences

- **Better:** a breach fails CI with one line; a rule that silently stops working fails its tests.
- **Worse / accepted cost:** the checks read source text with regular expressions, so an unusual declaration style
  could slip past `oneComponentPerFile` or `hookFileNames`. Judgement rules (one responsibility under the line limit,
  wording, design) stay with review and `frontend-code-audit`.

## How it is checked

`npm run architecture:structure` and `npm test` in the web workflow.

## Revisit when

- A regex check misses a breach once: move that check to the TypeScript compiler API.

## History

| Date | Change |
| --- | --- |
| 2026-11-26 | Accepted. Was web ADR 0010. |
| 2026-12-01 | Rewritten in the full ADR template; renumbered. |
