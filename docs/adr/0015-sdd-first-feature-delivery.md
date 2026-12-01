# ADR-0015: Every feature goes specification (SDD) → implementation → architecture audit → merge

| | |
| --- | --- |
| **Status** | Accepted |
| **Date** | 2026-11-26 |
| **Decided by** | the owner |
| **Area** | repository · delivery process |
| **Related** | [AGENTS.md](../../AGENTS.md#feature-delivery-order-mandatory), [specs](../specs/README.md), [audits](../audits/), quality targets MOD1, MOD2 |

## Context

Until the budget forecast work, features were documented only by the module page, ADRs and the architecture docs, and
checked only by the architecture tests. Most code is written with AI agents; without a written expectation there is
nothing to check their result against except the tests. The owner's work projects use a specification-first flow with
an audit at the end, with templates, checklists and skills in the Weretik/obsidian repository (`Templates/backend-sdd`,
`Templates/frontend-sdd`, `Architecture/Checklists`).

## Decision drivers

1. **Checkable result** — every feature has a written expectation (scenarios, acceptance criteria, file map) to audit
   against.
2. **MOD2** — rules are enforced; what tests cannot see, an audit does.
3. **Same process as at work** — the same skills and checklists.
4. **Proportionate** — a small fix does not need a specification.

## Options considered

| Option | Effort per feature | Meets the drivers | Main risk |
| --- | --- | --- | --- |
| **A. SDD first (backend and web), implementation with tests and docs, an architecture audit, merge on approval** | +1–2 hours of documents per feature | 1 ✅ 2 ✅ 3 ✅ 4 ✅ (short path for fixes) | slower first step |
| B. Code first, docs after | lowest | 1 ❌ 2 ⚠️ 3 ❌ 4 ✅ | docs describe whatever was built |
| C. Issues with acceptance criteria only | small | 1 ⚠️ 2 ⚠️ 3 ❌ 4 ✅ | no file map, no design to audit |

## Decision

**Option A.** Every feature, above all a new one:

1. **Specification:** a backend SDD and a web SDD (only the halves the feature touches) from the obsidian templates,
   stored in `docs/specs/backend` and `docs/specs/web`; ADRs for new lasting decisions in the same change.
2. **Implementation** from the SDD, with tests and docs in the same change.
3. **Architecture audit** against the SDD, the rules and the obsidian checklists: modules and layers, folders and files,
   component split and size, contract, data, idempotency and concurrency. Every finding is fixed or recorded with a
   reason.
4. **Merge** after the audit and green CI, on the owner's explicit approval.

A small fix that restores documented behaviour keeps the short path: fix, focused test, short note.

## Consequences

- **Better:** each feature can be checked against a written expectation; agents follow the SDD instead of guessing.
- **Worse / accepted cost:** more documents per feature and a slower start. Features built before this decision got
  SDDs written after the fact.

## How it is checked

`DocumentationIndexTests.Every_Specification_IsInTheIndex`; each SDD has an `audit.md` or `code-audit/`; the owner
merges only after the audit.

## Revisit when

- Specifications stop being read (no audit finds a mismatch for months), or the cost per feature clearly outweighs the
  findings.

## History

| Date | Change |
| --- | --- |
| 2026-11-26 | Accepted. Was repository ADR 0004. |
| 2026-12-01 | Rewritten in the full ADR template; renumbered. |
