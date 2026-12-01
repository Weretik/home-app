# ADR-0055: Branch names follow Conventional Branch, checked in CI

| | |
| --- | --- |
| **Status** | Accepted |
| **Date** | 2026-11-27 |
| **Decided by** | the owner |
| **Area** | repository · git process |
| **Related** | [ADR-0056](0056-conventional-commit-pr-titles.md), [AGENTS.md](../../AGENTS.md#branch-names) |

## Context

Branches were named by whoever opened them: agent sessions used generated names with random suffixes, which say nothing
about the change and differ between the repositories of one feature. The owner set one naming standard for all his
projects.

## Decision drivers

1. **A name says what the change is.**
2. **One feature, one name across repositories.**
3. **Enforced**, not only written.
4. **Free** — works on a free personal GitHub account.

## Options considered

| Option | Meets the drivers | Main risk |
| --- | --- | --- |
| **A. Conventional Branch `<type>/<3–6-word-kebab>`, a `branch name` workflow required for `main`** | 1 ✅ 2 ✅ 3 ✅ 4 ✅ | a wrong name means reopening the pull request |
| B. Convention in AGENTS.md only | 1 ✅ 2 ✅ 3 ❌ 4 ✅ | agents and people forget |
| C. GitHub ruleset branch-name restriction | 1 ✅ 2 ✅ 3 ✅ 4 ❌ | not on a free personal account; no explanation in the log |

## Decision

**Option A.** Every branch starts from `main` and is named `<type>/<short-kebab-case-description>`:

- types `feat`, `fix`, `hotfix`, `refactor`, `perf`, `docs`, `test`, `chore`;
- English, lowercase letters, digits and hyphens, 3 to 6 words (`feat/order-history-export`);
- the same name in every repository of one feature;
- no `claude`, random suffixes, hashes or dates; `dependabot/*` and `renovate/*` allowed.

`.github/workflows/branch-name.yml` (check `branch name`) fails a pull request whose branch breaks the rule; the check is
required for `main`.

## Consequences

- **Better:** branch names say what a change is and match across repositories.
- **Worse / accepted cost:** a pull request from a wrong name is reopened from a renamed branch.

## How it is checked

The required `branch name` check.

## Revisit when

- A release branch model is needed (then add a `release/*` type).

## History

| Date | Change |
| --- | --- |
| 2026-11-27 | Accepted. Was repository ADR 0007. |
| 2026-12-01 | Rewritten in the full ADR template; renumbered. |
