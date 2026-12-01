# ADR-0036: Branch names, commits and pull request titles follow Conventional Branch and Conventional Commits, checked in CI

| | |
| --- | --- |
| **Status** | Accepted |
| **Date** | 2026-11-27 |
| **Decided by** | the owner |
| **Area** | repository · git process |
| **Related** | [AGENTS.md: branch names](../../AGENTS.md#branch-names), [AGENTS.md: commits and pull requests](../../AGENTS.md#commits-and-pull-requests) |

## Context

Branches were named by whoever opened them: agent sessions used generated names with random suffixes, which say nothing
about the change and differ between the repositories of one feature. The first commits used Conventional Commits, but
the rule was never written down; pull requests are squash-merged, so the title becomes the commit on `main`, and titles
drifted to free style (`CI: check branch names …`). Agent sessions also added their own signatures (`Co-Authored-By`
lines, session links, "Generated with …"). The owner set one git standard for all his projects.

## Decision drivers

1. **A name says what the change is**, and `main` reads as a changelog.
2. **One feature, one branch name** across repositories.
3. **Checked where it lands** — the branch name and the squash title, not every branch commit.
4. **The history belongs to the owner** — no assistant signatures.
5. **Free** — works on a free personal GitHub account.

## Options considered

| Option | Meets the drivers | Main risk |
| --- | --- | --- |
| **A. Conventional Branch and Conventional Commits; `branch name` and `pr title` workflows required for `main`; no AI attribution** | 1 ✅ 2 ✅ 3 ✅ 4 ✅ (by hand) 5 ✅ | a wrong branch name means reopening the pull request |
| B. Conventions in AGENTS.md only | 1 ✅ 2 ✅ 3 ❌ 4 ⚠️ 5 ✅ | agents and people forget |
| C. A GitHub ruleset for branch names and a commitlint hook | 1 ✅ 2 ✅ 3 ❌ (the hook does not see the squash title) 4 ⚠️ 5 ❌ | rulesets are not on a free personal account; hooks run only where installed |
| D. Check every commit of the branch | 1 ⚠️ 2 ✅ 3 ❌ 4 ⚠️ 5 ✅ | squash throws those commits away |

## Decision

**Option A.**

- **Branches** start from `main` and are named `<type>/<short-kebab-case-description>`: types `feat`, `fix`, `hotfix`,
  `refactor`, `perf`, `docs`, `test`, `chore`; English, lowercase letters, digits and hyphens, 3 to 6 words
  (`feat/order-history-export`); the same name in every repository of one feature; no `claude`, random suffixes,
  hashes or dates; `dependabot/*` and `renovate/*` allowed.
- **Commit messages and pull request titles** are `<type>(<optional scope>): <description>` in English: the branch
  types plus `build`, `ci`, `style`, `revert`; scope optional, lowercase kebab-case; `!` before the colon marks a
  breaking change; the description states the result, starts lowercase, no trailing period, at most 100 characters
  (aim for 72). Dependabot titles get `build(deps)` / `ci(deps)` from `.github/dependabot.yml`.
- **No AI attribution anywhere:** no `Co-Authored-By` for an assistant, no session links, no "Generated with …" lines.
- `.github/workflows/branch-name.yml` (check `branch name`) and `.github/workflows/pr-title.yml` (check `pr title`,
  runs again when the title is edited) fail a pull request that breaks the rules; both are required for `main`.
  History already on `main` is not rewritten.

## Consequences

- **Better:** branch names say what a change is and match across repositories; `main` is a uniform changelog; release
  notes can be generated later; a wrong title is fixed by editing it.
- **Worse / accepted cost:** a pull request from a wrong branch name is reopened from a renamed branch; commits inside a
  branch are not checked, so agents and people follow the rule by hand.

## How it is checked

The required `branch name` and `pr title` checks.

## Revisit when

- A release branch model is needed (then add a `release/*` type), or releases need generated notes (then a changelog
  tool reading these titles).

## History

| Date | Change |
| --- | --- |
| 2026-11-27 | Accepted as two records: repository ADR 0007 (branches) and 0008 (commits). |
| 2026-12-01 | Rewritten in the full ADR template; the two records merged into one; renumbered. |
