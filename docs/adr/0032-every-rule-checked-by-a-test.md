# ADR-0032: Every backend rule is checked by a test, or marked review-only with a reason

| | |
| --- | --- |
| **Status** | Accepted |
| **Date** | 2026-11-26 |
| **Decided by** | the owner |
| **Area** | backend · rules, CI |
| **Related** | [ADR-0010](0010-folder-rules-enforced-by-tests.md), [rules: enforcement](../rules/backend.md#enforcement), [ADR-0049](0049-every-rule-has-a-check.md) (web), quality target MOD2 |

## Context

[ADR-0010](0010-folder-rules-enforced-by-tests.md) made the folder rules fail the build. The other rules in
[rules/backend.md](../rules/backend.md) and `AGENTS.md` were partly tested and partly only written down: one type per
file, central package versions, the solution layout, problem responses, `Idempotency-Key` and `If-Match`, rate limits,
queries that never write, one save per command, schema ownership, the migration snapshot, scope validation, secrets in
settings, the ADR and SDD indexes. Code written quickly, by people or AI agents, drifts from rules nothing checks; the
audit of spec expenses/005 ([audit](../audits/2026-11-26-expenses-budget-forecast.md)) found such drift.

## Decision drivers

1. **MOD2** — a broken rule turns CI red in the same pull request.
2. **Reliable checks** — read compiled types, the EF model or the OpenAPI document before source text.
3. **Honest exceptions** — named, with a reason, never a skipped test.

## Options considered

| Option | Effort | Meets the drivers | Main risk |
| --- | --- | --- | --- |
| **A. A test per mechanical rule; review-only rules marked with a reason in an enforcement table** | ~1 day, then a test per new rule | 1 ✅ 2 ✅ 3 ✅ | text-based checks are heuristics |
| B. Roslyn analyzers for the rules | ~3 days | 1 ✅ 2 ✅ 3 ⚠️ | heavier to write and maintain |
| C. Review checklists only | none | 1 ❌ 2 — 3 ⚠️ | rules erode |

## Decision

**Option A.**

- Every mechanically checkable rule has a test in `tests/ArchitectureTests` (or `tests/IntegrationTests` when it needs a
  database); CI runs them on every push. The rule names its test in the [enforcement table](../rules/backend.md#enforcement).
- Checks read, in this order of preference: compiled types, the EF model, the generated OpenAPI document, project files,
  and only then source text.
- A rule that needs judgement is marked **review only** with the reason and is checked by the audit of each feature.
- A justified exception is a named allow-list entry in the test with its reason and ADR.
- A new rule comes with its test in the same change, or with its review-only reason.

## Consequences

- **Better:** a broken rule fails CI before review, including contract and database rules (118 architecture tests
  today).
- **Worse / accepted cost:** text-based checks may need adjusting when the code style changes; they are kept short and
  say what they look at.

## How it is checked

The enforcement table in `rules/backend.md` and the tests it names; each feature audit checks the review-only rows.

## Revisit when

- A text-based check gives false results more than once (then move it to compiled types or an analyzer).

## History

| Date | Change |
| --- | --- |
| 2026-11-26 | Accepted. Was backend ADR 0029. |
| 2026-12-01 | Rewritten in the full ADR template; renumbered. |
