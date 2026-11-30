# Architecture review, 2026-11-29: after

The repeat of the [baseline review of 2026-11-27](2026-11-27-architecture-before.md) after the improvement work, for a
before → after comparison. Same level (Quick), same method (obsidian `Architecture/ArchitectPlan/analysis-by-steps.md`),
same [quality targets](../../api/docs/architecture/quality-targets.md). Code at `main` `0155433`. Every mark below was
checked again in the code, the tests or the deployment docs; nothing is carried over from the first review unchecked.

## What changed

Eight pull requests between the two reviews, one per finding, each with its ADR where the decision lasts:

| Pull request | Finding | What it did |
| --- | --- | --- |
| #48 | F8 | quality targets confirmed in numbers, module map and `AGENTS.md` refreshed, the baseline review |
| #51 | F1 | OpenTelemetry to Application Insights with a daily cap, an uptime job on `/health` every 15 minutes ([ADR 0044](../../api/docs/decisions/0044-telemetry-in-application-insights.md)) |
| #52 | F2 | the scheduler key runs the ticks only; a separate deploy check key reads for the post-deploy smoke ([ADR 0045](../../api/docs/decisions/0045-separate-deploy-check-key.md)) |
| #53 | F3 | the deploy risk recorded as accepted, with the conditions to revisit it |
| #54 | F4 | an expense added offline is queued and sent once when the network is back ([web SDD expenses/007](../../web/docs/specs/expenses/007-offline-expense-add/README.md)) |
| #55 | F5 | a session ends 90 days after sign-in at the latest; "sign out everywhere" ([ADR 0046](../../api/docs/decisions/0046-session-max-age-and-sign-out-everywhere.md)) |
| #56, #58 | F7 | a typed id for every entity, value objects as `readonly record struct`, aggregate roots checked by tests ([ADR 0047](../../api/docs/decisions/0047-typed-ids-for-every-entity.md), [ADR 0048](../../api/docs/decisions/0048-value-objects-and-checked-aggregate-roots.md)) |

## Boundaries

Only the rows that changed since the baseline.

| Outside party | Before | After |
| --- | --- | --- |
| cron-job.org, GitHub Actions cron | `SCHEDULER_KEY` runs the ticks **and reads every section** | runs the ticks only: `SchedulerKey.Refusal` guards the two tick endpoints, and no authentication scheme accepts the key |
| GitHub Actions deploy | `DATABASE_CONNECTION_STRING` and `SCHEDULER_KEY` | `DATABASE_CONNECTION_STRING` and `DEPLOY_CHECK_KEY` (read-only, `GET`/`HEAD`, `DeployCheckKeyAuthenticationHandler`); held only in GitHub, never given to cron-job.org; full-rights connection string accepted as a risk (F3) |
| Azure Application Insights | none | request timings and failures, no request bodies; daily cap 0.1 GB |
| The family members' devices | a session lives while it is used | a session ends at most 90 days after sign-in (`Session.MaxAge`), and one action signs out every device |

## Internal structure

- The same 7 modules with five layers each.
- Backend architecture tests: 56 test methods at the baseline commit `6f4a02e`, 66 now (115 cases with theories).
  New: the deploy check scope, typed ids (`TypedIdTests`), value objects (`ValueObjectTests`) and aggregate roots
  (`AggregateRootTests`), grouped in `ArchitectureTests/DomainModel/`.
- The aggregate-root tests found one real gap on their first run: the scheduler heartbeat was stored with an `int` key
  outside the entity rules. It now has a typed id, in a new table, migrated add first and remove later (#58, #59).
- A Domain value was returned over HTTP as is (`AmountStep` in the budget response); it is now an Application read
  record, `AmountStepItem`.
- Path from the module map to a handler is unchanged: module map → module doc → one use case = one folder.

## Targets

| Target | Before | After | Evidence |
| --- | --- | --- | --- |
| SEC1 every request without a session gets 401, except the list | ✅ | ✅ | `AuthorizationRulesTests.Only_TheListedEndpoints_AreAnonymous`; the deploy check scheme allows only `GET`/`HEAD` |
| SEC2 a session ends after 30 days without use, sign-out revokes it | ⚠️ | ✅ | 30 days sliding plus a 90-day cap from sign-in, "sign out everywhere" (`Session.Lifetime`, `Session.MaxAge`, `SignOutEverywhereEndpoint`) |
| SEC3 0 outside keys can read family data | ❌ | ⚠️ | the key held by an outside service (cron-job.org) no longer reads (F2 fixed); GitHub still holds two keys that read (F3, accepted); the Telegram webhook secret still comes from the bot token (F6, later) |
| OFF1 shopping and to-do screens work offline | ✅ | ✅ | unchanged; manual airplane-mode check still pending |
| OFF2 an offline expense is sent within 1 minute, exactly once | ❌ | ✅ in tests | `web/src/features/expenses/data/writes-api.ts` uses the shared offline queue with an `Idempotency-Key` per entry; the manual check on a phone is pending |
| COST1 0 ₴ on top of the database | ✅ | ✅ | App Service F1, Static Web Apps Free, Application Insights under the free 5 GB with a 0.1 GB daily cap, cron-job.org free |
| PERF1 API P95 ≤ 0.4 s | ❓ | ❓ measurable, not read yet | telemetry is on (`TelemetryRegistration.UseAzureMonitor`); the value is read in Application Insights → Performance |
| PERF2 first request after sleep ≤ 3 s | ❓ | ❓ measurable, not read yet | the same: Application Insights → Performance, the first request of a day |
| MOD1 a new section in one evening | ✅ recipe | ✅ recipe | time still not measured; no new section was added |
| MOD2 CI red on a broken rule | ✅ | ✅ | more rules now fail CI: typed ids, value objects, aggregate roots |
| MOD3 any file at most 2 steps from the module map | ✅ | ✅ | the map was refreshed (F8) |

Before: 6 met, 1 partly, 2 missed, 2 not measurable. After: 8 met (one of them in tests only), 1 partly, 0 missed,
2 measurable but not read yet.

## Findings

| Id | Finding | Before | After |
| --- | --- | --- | --- |
| F1 | No telemetry and no alerts | High | fixed (#51); the speed values still need reading, see the next steps |
| F2 | The scheduler key also reads every section | Medium | fixed (#52) |
| F3 | A full-rights connection string in GitHub, no required approval | Medium | accepted on 2026-11-28; revisit when a third person gets write access to the repository or the hosting |
| F4 | No offline queue for expenses | Medium | fixed (#54) |
| F5 | No upper session lifetime, no "sign out everywhere", no CSP | Medium | lifetime and sign-out fixed (#55); the Content Security Policy is still open (Low, later) |
| F6 | The Telegram webhook secret is derived from the bot token | Low | open, later |
| F7 | DDD rules not adopted: typed ids, value objects, aggregate roots | Medium | fixed (#56, #58) |
| F8 | The module map and `AGENTS.md` are stale | Low | fixed (#48) |

New since the baseline:

| Id | Finding | Evidence | Target | Severity |
| --- | --- | --- | --- | --- |
| N1 | Seven Dependabot pull requests wait, five of them major versions (.NET 11 packages, TypeScript 7, ESLint 10) | open pull requests #1, #44–#47, #49, #50 | MOD2 | Low: nothing breaks today, but the gap grows and a security fix later lands on top of several majors |

## Next steps

| Step | Why | Who |
| --- | --- | --- |
| Read P95 and the first request after sleep in Application Insights and write them into the quality targets | PERF1 and PERF2 are the only targets without a value | The owner (portal), then a docs change |
| Check an offline expense on a phone, and the shopping list in airplane mode | OFF1 and OFF2 are met in code and tests, not yet by hand | The owner |
| Content Security Policy for the web app | the rest of F5 | later |
| A random Telegram webhook secret | F6 | later |
| Take the Dependabot pull requests one by one, minor versions first | N1 | when convenient |

## Strengths

- Every fix arrived as its own small pull request with tests, docs and, for a lasting decision, an ADR.
- The rules are stricter than before and still checked by CI, not by memory: 56 → 66 architecture test methods.
- The first new test found a real gap, which is the point of checking rules in code.
- No change needed a risky migration: the one schema change went add first, remove later.
