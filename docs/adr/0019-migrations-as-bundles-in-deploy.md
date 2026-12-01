# ADR-0019: Production migrations run as EF Core bundles in the deploy job, before the new version starts

| | |
| --- | --- |
| **Status** | Accepted; the risk of the full-rights key is accepted in [review finding F3](../architecture-review/fixes.md#f3-a-full-rights-database-key-in-ci-no-required-approval) |
| **Date** | 2026-11-26 |
| **Decided by** | the owner |
| **Area** | backend · data, delivery |
| **Related** | [ADR-0005](0005-schema-per-module.md), [ADR-0013](0013-azure-free-hosting.md), [deploy.md](../deploy.md#database), quality targets SEC3, MOD2 |

## Context

The API never migrates the database on start in production: with several instances or a restart loop that races, and
a failed migration would leave the app down. The free App Service has no deployment slots, so the new version starts
right after the deploy. With the first module, something must apply migrations before the new version runs, and the
old version must keep working if it fails.

## Decision drivers

1. **No downtime from a migration** — a failed migration stops the deploy, the running version stays.
2. **Order** — the schema is ready before the code that needs it.
3. **No manual step** — a merge to `main` is enough.
4. **SEC3** — as few places with a database password as possible.

## Options considered

| Option | Meets the drivers | Main risk |
| --- | --- | --- |
| **A. One self-contained bundle per module (`dotnet ef migrations bundle`), run in the deploy job with the `DATABASE_CONNECTION_STRING` secret of the `production` environment** | 1 ✅ 2 ✅ 3 ✅ 4 ⚠️ | a full-rights password in GitHub |
| B. `Database.Migrate()` on start | 1 ❌ 2 ✅ 3 ✅ 4 ✅ | a failed migration crashes the app on start |
| C. SQL scripts (`dotnet ef migrations script`) run by hand | 1 ✅ 2 ⚠️ 3 ❌ 4 ✅ | forgotten steps |
| D. A migration job inside Azure (WebJob, container job) | 1 ✅ 2 ✅ 3 ✅ 4 ✅ | WebJobs need always-on, not available on F1 |

## Decision

**Option A.**

- The build job makes one bundle per module and uploads them as the `migrations` artifact.
- The deploy job runs every bundle against `DATABASE_CONNECTION_STRING` (GitHub environment `production`) before
  deploying the API. A missing secret or a failed migration stops the deploy.
- Every migration keeps the previous release working: add first, remove in a later release (for example
  [#58/#59](../architecture-review/fixes.md#f7-the-domain-model-rules-are-not-used)).
- A new module adds its bundle line to the workflow.

## Consequences

- **Better:** schema and code arrive in order with no manual step; a failure never takes the site down.
- **Worse / accepted cost:** the GitHub runner needs network access to the database, which the provider allows; the
  connection string lives in two places (App Service and GitHub), and a password change updates both; the key has full
  rights (finding F3, accepted on 2026-11-28).

## How it is checked

`ConfigurationRulesTests.Production_DoesNotMigrateOnStartup`; `DataOwnershipTests.The_Migrations_MatchTheModel`; the
deploy job in `.github/workflows/api.yml`.

## Revisit when

- A third person gets write access to the repository or the hosting, or the data cannot be re-entered (then a
  migrations-only database role and a required approval, finding F3).

## History

| Date | Change |
| --- | --- |
| 2026-11-26 | Accepted. Was backend ADR 0016. |
| 2026-11-28 | The full-rights key in CI accepted as a risk (review F3). |
| 2026-12-01 | Rewritten in the full ADR template; renumbered. |
