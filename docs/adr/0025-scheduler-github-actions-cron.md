# ADR-0025: A GitHub Actions cron calls the ticks every 15 minutes

| | |
| --- | --- |
| **Status** | Accepted; amended by [ADR-0043](0043-external-cron-and-scheduler-heartbeat.md): cron-job.org is the main scheduler, this cron is the backup |
| **Date** | 2026-11-26 |
| **Decided by** | the owner |
| **Area** | backend · background work, delivery |
| **Related** | [ADR-0006](0006-outbox-with-scheduled-tick.md), [ADR-0024](0024-notifications-module-and-telegram-webhook.md), [ADR-0045](0045-separate-deploy-check-key.md), quality targets COST1, SEC3 |

## Context

[ADR-0006](0006-outbox-with-scheduled-tick.md) leaves the outbox and every scheduled job to an outside scheduler that
calls an HTTP endpoint with a shared key. Until the Telegram bot nothing needed it; now digests must go out at fixed
Kyiv times and the outbox must be drained. The API is on App Service F1: no Always On, no continuous WebJobs. The
repository `Weretik/home-app` is public, so GitHub Actions minutes are free.

## Decision drivers

1. **COST1** — 0 ₴.
2. **Accurate enough** — reminders within about a quarter of an hour.
3. **Nothing else to host or watch.**
4. **SEC3** — the key held by the scheduler can do as little as possible.

## Options considered

| Option | Cost per month | Accuracy | Meets the drivers | Main risk |
| --- | --- | --- | --- | --- |
| **A. GitHub Actions `schedule` (cron `*/15`)** | 0 ₴ (public repository) | runs can start 5–15 min late or be skipped under load | 1 ✅ 2 ⚠️ 3 ✅ 4 ✅ | GitHub disables schedules after 60 days without activity |
| B. Azure Functions timer trigger | storage account ~$0.05–1 | to the minute | 1 ⚠️ 2 ✅ 3 ❌ 4 ✅ | another resource to deploy and watch |
| C. External cron service (cron-job.org) | 0 ₴ | to the minute | 1 ✅ 2 ✅ 3 ⚠️ 4 ✅ | one more account outside GitHub and Azure |

## Decision

**Option A** (owner, 2026-11-26).

- `.github/workflows/scheduler.yml` runs on cron `*/15 * * * *` and on `workflow_dispatch`. Each run calls
  `POST /internal/notifications/tick`, then `POST /internal/outbox/tick`, with `X-Scheduler-Key` from the secret
  `SCHEDULER_KEY` (= App Service `OutboxTick__Key`), retrying a few times while the API wakes up.
- Without the secret the workflow ends with a notice instead of failing.
- Digests have windows of several hours, so a late or skipped run is caught up inside the window; outside it a digest is
  skipped rather than sent at an odd hour.

## Consequences

- **Better:** no cost, nothing else to host.
- **Worse / accepted cost:** times are accurate to about a quarter of an hour; a run that wakes the API takes up to a
  minute. If the repository became private, minutes would count against the 2 000-minute free quota.
- **Changed later:** GitHub runs turned out to be skipped for hours at times, so cron-job.org became the main clock and
  the API records a heartbeat ([ADR-0043](0043-external-cron-and-scheduler-heartbeat.md)).

## How it is checked

`AuthorizationRulesTests` lists both ticks with "the scheduler key header"; the heartbeat warns when ticks stop
([ADR-0043](0043-external-cron-and-scheduler-heartbeat.md)).

## Revisit when

- The repository becomes private, or reminders must be on the minute.

## History

| Date | Change |
| --- | --- |
| 2026-11-26 | Accepted. Was backend ADR 0034. |
| 2026-11-27 | Amended by ADR-0043 (cron-job.org main, GitHub backup). |
| 2026-12-01 | Rewritten in the full ADR template; renumbered. |
