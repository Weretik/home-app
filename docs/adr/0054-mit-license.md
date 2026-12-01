# ADR-0054: The code is published under the MIT License

| | |
| --- | --- |
| **Status** | Accepted |
| **Date** | 2026-11-27 |
| **Decided by** | the owner |
| **Area** | repository · licence |
| **Related** | [LICENSE](../../LICENSE), [ADR-0037](0037-scheduler-github-actions-cron.md) |

## Context

The repository is public (the free GitHub Actions scheduler relies on that), but it had no licence, so by default nobody
could legally reuse any of it. The owner wants others to be able to take the code, as usual for a pet project and a
portfolio, provided they credit him. The family's data is not in the repository.

## Decision drivers

1. **Reuse allowed**, also commercially.
2. **Credit kept** — the one condition.
3. **Little ceremony.**

## Options considered

| Option | Meets the drivers | Main risk |
| --- | --- | --- |
| **A. MIT** | 1 ✅ 2 ✅ 3 ✅ | no patent grant |
| B. Apache-2.0 | 1 ✅ 2 ✅ 3 ⚠️ (NOTICE file, patent clauses) | more than a family site needs |
| C. CC BY 4.0 | 1 ✅ 2 ✅ 3 ✅ | made for content, not code |
| D. PolyForm Noncommercial (as the owner's work repos) | 1 ❌ 2 ✅ 3 ✅ | forbids commercial reuse |
| E. No licence | 1 ❌ 2 — 3 ✅ | nobody may legally reuse |

## Decision

**Option A.** The whole repository (API, web app, docs and workflows) is under the MIT License: `LICENSE` at the root
with `Copyright (c) 2026 Vitaliy Tsiupin`, `"license": "MIT"` in `web/package.json`, and a License section in the
README.

## Consequences

- **Better:** anyone may use, copy, change and sell the code if every copy keeps the copyright notice and licence text.
- **Worse / accepted cost:** no warranty and no patent grant.
- Data is not code: the family's records live only in the database and in import scripts outside the repository;
  secrets were never committed. Third-party packages keep their own licences.

## How it is checked

`ConfigurationRulesTests.Committed_Settings_HoldNoSecrets`; the `LICENSE` file.

## Revisit when

- The project starts holding code that must not be reused (then that code goes to a private repository).

## History

| Date | Change |
| --- | --- |
| 2026-11-27 | Accepted. Was repository ADR 0006. |
| 2026-12-01 | Rewritten in the full ADR template; renumbered. |
