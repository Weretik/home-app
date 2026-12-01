# ADR-0064: cron-job.org calls the ticks, the GitHub cron is the backup, and the API keeps a heartbeat

| | |
| --- | --- |
| **Status** | Accepted; amends [ADR-0037](0037-scheduler-github-actions-cron.md) |
| **Date** | 2026-11-27 |
| **Decided by** | the owner |
| **Area** | backend · background work, operations |
| **Related** | [ADR-0006](0006-outbox-with-scheduled-tick.md), [ADR-0066](0066-separate-deploy-check-key.md), [ADR-0078](0078-value-objects-and-checked-aggregate-roots.md), [deploy.md: scheduler](../deploy.md#scheduler), quality targets COST1, SEC3 |

## Context

On the bot's first night (26 → 27.11) GitHub ran the `*/15 * * * *` schedule only once, at 05:20 UTC (07:20 Kyiv),
before the 08:00–11:59 morning window. No tick came inside the window, so no morning digest was planned. Nothing showed
it: the page looked normal and the deploy was green. GitHub documents that scheduled runs may be delayed or dropped
under load; for a new repository with little activity it drops most of them.

## Decision drivers

1. **Ticks every 15 minutes, really.**
2. **COST1** — free.
3. **A silent clock is visible** within an hour, not on a quiet morning.
4. **Two schedulers are safe together.**

## Options considered

| Option | Cost | Meets the drivers | Main risk |
| --- | --- | --- | --- |
| **A. cron-job.org as the main clock, GitHub cron as backup, a heartbeat row and a "silent" flag on the status page and in the deploy** | 0 ₴ | 1 ✅ 2 ✅ 3 ✅ 4 ✅ | an outside account holds the scheduler key |
| B. Azure Logic Apps (Consumption) recurrence | ~$0.01 a month (a few thousand actions) | 1 ✅ 2 ⚠️ 3 ⚠️ 4 ✅ | another Azure resource |
| C. Azure Functions timer | storage account cost | 1 ✅ 2 ⚠️ 3 ⚠️ 4 ✅ | another deployable |
| D. Keep GitHub only | 0 ₴ | 1 ❌ 2 ✅ 3 ❌ 4 ✅ | dropped runs |

## Decision

**Option A.**

- A free cron-job.org account runs two jobs every 15 minutes: `POST /internal/notifications/tick` and
  `POST /internal/outbox/tick`, each with `X-Scheduler-Key` = `OutboxTick__Key`. The GitHub cron stays as a backup;
  deliveries have unique keys and handlers are idempotent, so both together are safe.
- Every keyed notifications tick first records its time (its own command `RecordTick`, before `RunTick`, so a failing
  plan still counts). Since [ADR-0078](0078-value-objects-and-checked-aggregate-roots.md) the heartbeat is an entity
  with a typed id in `notifications.scheduler_heartbeats`.
- `GET /api/notifications/status` returns `lastTickAtUtc` and `schedulerSilent` (no tick for more than an hour, or
  never). The «Телеграм» page shows a red alert; the deploy prints a GitHub warning (not a failure: right after a first
  deploy no tick has come yet).
- A separate cron-job.org job calls `/health` every 15 minutes and e-mails after two failures
  ([ADR-0065](0065-telemetry-in-application-insights.md)).

## Consequences

- **Better:** a stopped scheduler is visible within an hour; the 15-minute pings keep the free instance warm.
- **Worse / accepted cost:** one more outside account; its key could only run ticks after
  [ADR-0066](0066-separate-deploy-check-key.md). One small table and one extra update per tick.

## How it is checked

The status page alert; the deploy warning step; heartbeat integration tests.

## Revisit when

- cron-job.org changes its free plan, or ticks must be more precise than 15 minutes.

## History

| Date | Change |
| --- | --- |
| 2026-11-27 | Accepted. Was backend ADR 0043. |
| 2026-11-29 | The heartbeat moved to a typed-id table (ADR-0078, #58/#59). |
| 2026-12-01 | Rewritten in the full ADR template; renumbered. |
