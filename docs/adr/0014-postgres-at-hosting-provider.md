# ADR-0014: PostgreSQL is a separate database at the hosting provider the owner already pays for

| | |
| --- | --- |
| **Status** | Accepted |
| **Date** | 2026-11-26 |
| **Decided by** | the owner |
| **Area** | repository · data |
| **Related** | [ADR-0005](0005-schema-per-module.md), [ADR-0013](0013-azure-free-hosting.md), [deploy.md](../deploy.md#database), quality target COST1 |

## Context

The API needs PostgreSQL. The owner already pays for a hosting plan (adm.tools) that includes PostgreSQL with several
databases and no free-tier limits; another personal project already uses it from Google Cloud Run. The data here is
small: about 1 200 expenses a year, hundreds of notes, gifts and to-dos.

## Decision drivers

1. **COST1** — nothing to pay on top of what is already paid.
2. **No hard limits** — free tiers that pause, expire or cap storage are a risk for family finances.
3. **Plain PostgreSQL** — EF Core with Npgsql, movable with `pg_dump`.

## Options considered

| Option | Cost per month | Meets the drivers | Main risk |
| --- | --- | --- | --- |
| **A. A new database on the existing provider's PostgreSQL** | 0 ₴ extra (already paid) | 1 ✅ 2 ✅ 3 ✅ | shared server with another project; latency Azure → provider |
| B. Azure Database for PostgreSQL Flexible Server | B1ms ~$13–15 (12 months free on a new account only) | 1 ❌ 2 ✅ 3 ✅ | cost after the free year |
| C. Neon free tier | 0 ₴ | 1 ✅ 2 ⚠️ (0.5 GB, compute pauses, cold start) 3 ✅ | limits and pauses |
| D. Supabase free tier | 0 ₴ | 1 ✅ 2 ⚠️ (project pauses after a week idle) 3 ✅ | pauses |

## Decision

**Option A.**

- A separate database for this project on that server, owned by its own user created in the panel.
- Inside it, one schema per backend module with its own migration history ([ADR-0005](0005-schema-per-module.md)).
- The connection string comes only from `ConnectionStrings:Database`; the steps are in [deploy.md](../deploy.md#database).

## Consequences

- **Better:** no new service and no limits; one connection string.
- **Worse / accepted cost:** the server's resources are shared with the other project, so a heavy query in one affects
  the other; each request goes from Azure (Poland Central) to the provider over the internet (counted in PERF1);
  remote access is open, SSL settings follow the other project.
- **Portable:** moving means `pg_dump` of the database (or one module's schema) and a new connection string.

## How it is checked

COST1 in the bills; PERF1 dependency times in Application Insights show the database share of each request.

## Revisit when

- Database calls dominate the API P95 (PERF1), the provider plan changes, or the data must stay inside Azure.

## History

| Date | Change |
| --- | --- |
| 2026-11-26 | Accepted. Was repository ADR 0003. |
| 2026-12-01 | Rewritten in the full ADR template with options and costs; renumbered. |
