# ADR-0056: Commits and pull request titles follow Conventional Commits, checked in CI; no AI attribution

| | |
| --- | --- |
| **Status** | Accepted |
| **Date** | 2026-11-27 |
| **Decided by** | the owner |
| **Area** | repository · git process |
| **Related** | [ADR-0055](0055-conventional-branch-names.md), [AGENTS.md](../../AGENTS.md#commits-and-pull-requests) |

## Context

The first commits used Conventional Commits, but the rule was never written down. Pull requests are squash-merged, so
the title becomes the commit on `main`, and titles drifted to free style (`CI: check branch names …`). Agent sessions
also added their own signatures (`Co-Authored-By` lines, session links, "Generated with …"). The owner set one commit
standard for all his projects.

## Decision drivers

1. **`main` reads as a changelog.**
2. **Checked where it lands** — the squash title, not branch commits.
3. **The history belongs to the owner** — no assistant signatures.

## Options considered

| Option | Meets the drivers | Main risk |
| --- | --- | --- |
| **A. Conventional Commits; a `pr title` workflow required for `main`; no AI attribution** | 1 ✅ 2 ✅ 3 ✅ (by hand) | branch commits are not checked |
| B. A commit-msg hook with commitlint | 1 ⚠️ 2 ❌ (does not see the squash title) 3 ⚠️ | runs only where installed |
| C. Check every commit of the branch | 1 ⚠️ 2 ❌ 3 ⚠️ | squash throws those commits away |

## Decision

**Option A.** Every commit message and pull request title is `<type>(<optional scope>): <description>`, in English:

- types: the branch types plus `build`, `ci`, `style`, `revert`;
- scope optional, lowercase kebab-case (`expenses`, `web`, `api`, `ci`); `!` before the colon marks a breaking change;
- the description states the result, starts lowercase, no trailing period, at most 100 characters (aim for 72);
- no AI attribution anywhere: no `Co-Authored-By` for an assistant, no session links, no "Generated with …" lines;
- Dependabot titles get `build(deps)` / `ci(deps)` from `.github/dependabot.yml`.

`.github/workflows/pr-title.yml` (check `pr title`) fails a pull request whose title breaks the format and runs again
when the title is edited; it is required for `main`. History already on `main` is not rewritten.

## Consequences

- **Better:** `main` is a uniform changelog; release notes can be generated later; a wrong title is fixed by editing it.
- **Worse / accepted cost:** commits inside a branch are not checked; agents and people follow the rule by hand.

## How it is checked

The required `pr title` check.

## Revisit when

- Releases need generated notes (then add a changelog tool reading these titles).

## History

| Date | Change |
| --- | --- |
| 2026-11-27 | Accepted. Was repository ADR 0008. |
| 2026-12-01 | Rewritten in the full ADR template; renumbered. |
