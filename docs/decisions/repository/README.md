# Decisions (ADRs)

Repository-wide decisions (structure, hosting, database server, delivery process). Backend and web decisions are the other two series:
[docs/decisions/backend](../backend/README.md) and [docs/decisions/web](../web/README.md).

Short records of decisions that are expensive to change. Free format: context, decision, consequences, half a page.
New file: `NNNN-short-name.md`, next number in order.

| # | Decision | Status |
| --- | --- | --- |
| [0001](0001-monorepo-on-the-template.md) | One repository, built on fullstack-modular-template | Accepted |
| [0002](0002-azure-free-hosting.md) | Hosting on Azure free tiers, deployment from GitHub Actions | Accepted |
| [0003](0003-postgres-at-hosting-provider.md) | PostgreSQL: a separate database at the existing hosting provider | Accepted |
| [0004](0004-sdd-first-feature-delivery.md) | Every feature: SDD first, then implementation, then an architecture audit | Accepted |
| [0005](0005-post-deploy-smoke-reads-every-section.md) | Tests use real-format secrets, outside clients run for real, the deploy reads every section | Accepted |
| [0006](0006-mit-license.md) | The code is published under the MIT License | Accepted |
| [0007](0007-conventional-branch-names.md) | Branch names follow Conventional Branch, checked in CI | Accepted |
| [0008](0008-conventional-commit-pr-titles.md) | Commits and pull request titles follow Conventional Commits, checked in CI; no AI attribution | Accepted |
| [0009](0009-one-documentation-folder.md) | All documentation in one root folder | Accepted |
| — | Authentication: done in the backend, [ADR 0037](../backend/0037-google-sign-in-with-server-sessions.md) | Closed |
