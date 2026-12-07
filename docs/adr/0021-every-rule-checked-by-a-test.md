# ADR-0021: Every architecture rule, backend and web, has an automated check or a written reason why it is review only

| | |
| --- | --- |
| **Status** | Accepted |
| **Date** | 2026-11-26 |
| **Decided by** | the owner |
| **Area** | repository · rules, CI |
| **Related** | [ADR-0010](0010-folder-rules-enforced-by-tests.md), [ADR-0030](0030-feature-folders-checked-in-ci.md), [backend rules: enforcement](../rules/backend.md#enforcement), [web rules](../rules/web.md), quality target MOD2 |

## Context

[ADR-0010](0010-folder-rules-enforced-by-tests.md) and [ADR-0030](0030-feature-folders-checked-in-ci.md) made the
folder rules fail the build. The other rules of both halves were partly tested and partly only written down:

- **backend:** one type per file, central package versions, the solution layout, problem responses, `Idempotency-Key`
  and `If-Match`, rate limits, queries that never write, one save per command, schema ownership, the migration
  snapshot, scope validation, secrets in settings, the ADR and SDD indexes;
- **web:** one component per file, file naming, import direction between `app/`, `features/`, `platform/` and
  `api-client/`, no empty or wrapper folders, no dump file names, no literal colours, never indexed, tests next to
  logic.

Code written quickly, by people or AI agents, drifts from rules nothing checks. The audits of 2026-11-26
([expenses/005](../audits/2026-11-26-expenses-budget-forecast.md) and the web audit) found such drift in both halves.

## Decision drivers

1. **MOD2** — a broken rule turns CI red in the same pull request, with a line naming the file and the fix.
2. **Reliable checks** — read compiled types, the EF model or the OpenAPI document before source text.
3. **A check that stops working fails its own tests.**
4. **Honest exceptions** — named, with a reason, never a skipped test; judgement rules are named as review only.

## Options considered

| Option | Effort | Meets the drivers | Main risk |
| --- | --- | --- | --- |
| **A. A test per mechanical rule in each half; review-only rules marked with a reason in an enforcement table** | ~2 days, then a check per new rule | 1 ✅ 2 ✅ 3 ✅ 4 ✅ | text-based checks are heuristics |
| B. Roslyn analyzers and custom ESLint rules for everything | ~1 week | 1 ✅ 2 ✅ 3 ✅ 4 ⚠️ | heavy for folder-level rules, more to maintain |
| C. Review checklists only | none | 1 ❌ 2 — 3 ❌ 4 ⚠️ | rules erode |

## Decision

**Option A**, in both halves.

- **Backend.** Every mechanically checkable rule has a test in `tests/ArchitectureTests` (or `tests/IntegrationTests`
  when it needs a database); CI runs them on every push. The rule names its test in the
  [enforcement table](../rules/backend.md#enforcement). Checks read, in this order of preference: compiled types, the
  EF model, the generated OpenAPI document, project files, and only then source text.
- **Web.** [rules/web.md](../rules/web.md) ends with a table: every rule and its check. The checks live in
  `tools/architecture/` (`folder-rules.mjs`, `file-rules.mjs`, `import-rules.mjs`, `app-rules.mjs`, listed in
  `rules.mjs`) and run as `npm run architecture:structure`; `rules.test.mjs` gives each rule a breaking and a clean
  tree. Package-level rules stay in ESLint (`no-restricted-globals` for `fetch`, `no-restricted-imports` for `axios`
  and for `openapi-fetch` outside `src/api-client`).
- A rule that needs judgement is marked **review only** with the reason and is checked by the audit of each feature.
- A justified exception is a named allow-list entry in the check, with its reason and ADR.
- A new rule comes with its check in the same change, or with its review-only reason.

## Consequences

- **Better:** a broken rule fails CI before review, including contract and database rules (117 backend architecture
  tests and 16 web structure rules today).
- **Worse / accepted cost:** checks that read source text with regular expressions may need adjusting when the code
  style changes, and an unusual declaration style could slip past one; they are kept short and say what they look at.
  Judgement rules (one responsibility under the line limit, wording, design) stay with review and the feature audit.

## How it is checked

The enforcement tables in `rules/backend.md` and `rules/web.md` and the checks they name; `dotnet test
api/tests/ArchitectureTests`, `npm run architecture:structure` and `npm test` in CI; each feature audit checks the
review-only rows.

## Revisit when

- A text-based check gives a false result or misses a breach more than once: move it to compiled types, an analyzer
  or the TypeScript compiler API.

## History

| Date | Change |
| --- | --- |
| 2026-11-26 | Accepted as two records: backend ADR 0029 and web ADR 0010. |
| 2026-12-01 | Rewritten in the full ADR template; the backend and web records merged into one; renumbered. |
