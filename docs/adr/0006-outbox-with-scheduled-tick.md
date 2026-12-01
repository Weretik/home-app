# ADR-0006: Side effects go through an outbox delivered by a scheduled HTTP tick

| | |
| --- | --- |
| **Status** | Accepted; the scheduler is chosen in [ADR-0037](0037-scheduler-github-actions-cron.md) and [ADR-0064](0064-external-cron-and-scheduler-heartbeat.md) |
| **Date** | 2026-11-16 |
| **Decided by** | the owner |
| **Area** | backend · background work |
| **Related** | [ADR-0013](0013-azure-free-hosting.md), [ADR-0038](0038-integration-events-through-the-outbox.md), [ADR-0036](0036-notifications-module-and-telegram-webhook.md), quality target COST1 |

## Context

Some changes must cause work outside the database transaction: a Telegram message, a Web Push notification, an event
for another module. Doing it inside the request makes the request slow and fails it when Telegram is down; doing it
after the commit loses the message if the process stops between the two. The API runs on App Service F1
([ADR-0013](0013-azure-free-hosting.md)): no always-on, the instance sleeps after about 20 minutes idle, so a
background thread or a hosted job server would not run reliably. A message broker is extra infrastructure and cost.

## Decision drivers

1. **No lost messages** — a message exists if and only if the data change was saved.
2. **COST1** — 0 ₴: no broker, no paid job service.
3. **Works on a sleeping free host** — nothing may depend on a background thread.
4. **Safe repeats** — a delivery can be retried without doubling the effect.

## Options considered

| Option | Cost per month | Effort | Meets the drivers | Main risk |
| --- | --- | --- | --- | --- |
| **A. Outbox table per module, written in the same transaction; an external scheduler calls `POST /internal/outbox/tick`** | 0 ₴ (free scheduler) | ~1 day, shared in `BuildingBlocks` | 1 ✅ 2 ✅ 3 ✅ 4 ✅ | delivery delayed up to one tick |
| B. Send directly in the request | 0 ₴ | none | 1 ❌ 2 ✅ 3 ✅ 4 ❌ | a Telegram outage fails the user's save, or the message is lost |
| C. Hangfire / Quartz / `BackgroundService` in the API | 0 ₴ | ~0.5 day | 1 ✅ 2 ✅ 3 ❌ 4 ✅ | does not run while F1 sleeps |
| D. Azure Service Bus or another broker + a worker | Service Bus Basic ~$0.05 per million ops, but a worker needs always-on or Functions | ~2 days | 1 ✅ 2 ⚠️ 3 ⚠️ 4 ✅ | more infrastructure for ~5 messages a day |

## Decision

**Option A.**

- Each module that has side effects writes `OutboxMessage` rows in its own schema in the same `SaveChangesAsync` as the
  data (`BuildingBlocks.Infrastructure/Outbox`).
- An external scheduler calls `POST /internal/outbox/tick` with the `X-Scheduler-Key` header every 15 minutes.
- A tick claims due messages with a conditional `UPDATE` and a 5-minute lease, runs their handlers, and on failure
  retries after `attempts²` minutes, at most 5 attempts; delivered messages are kept 7 days.
- Handlers must be safe to run twice (check state or dedupe).

A is the only option that meets all four drivers at this load (about 5 messages a day).

## Consequences

- **Better:** nothing is lost on a crash; no broker; the API can sleep.
- **Worse / accepted cost:** delivery waits up to one tick (15 minutes); every handler must be idempotent; the
  scheduler is an outside dependency, watched by a heartbeat ([ADR-0064](0064-external-cron-and-scheduler-heartbeat.md)).
- **Follow-up:** moving to a broker later changes only the delivery step, not the writers.

## How it is checked

`HostRulesTests.Nothing_RunsInTheBackground` (no hosted services), the outbox unit tests in `UnitTests/BuildingBlocks`,
integration tests of the tick endpoint; `AuthorizationRulesTests` lists the tick as key-protected.

## Revisit when

- A message must arrive within seconds, not minutes, or volume grows past a few thousand messages a day.
- The API moves to a host with always-on background work.

## History

| Date | Change |
| --- | --- |
| 2026-11-16 | Accepted (from the template, Cloud Scheduler as the example). Was backend ADR 0006. |
| 2026-12-01 | Rewritten in the full ADR template with this project's host, interval and retry numbers; renumbered. |
