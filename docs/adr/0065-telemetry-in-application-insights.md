# ADR-0065: Telemetry goes to Application Insights through OpenTelemetry; alerts stay free

| | |
| --- | --- |
| **Status** | Accepted |
| **Date** | 2026-11-27 |
| **Decided by** | the owner |
| **Area** | backend · observability |
| **Related** | [review F1](../architecture-review/fixes.md#f1-no-telemetry-and-no-alerts), [deploy.md: telemetry](../deploy.md#telemetry-and-alerts), [ADR-0064](0064-external-cron-and-scheduler-heartbeat.md), quality targets PERF1, PERF2, COST1 |

## Context

The 2026-11-27 architecture review ([before](../architecture-review/2026-11-27-review-before.md), finding F1) found no
telemetry and no alerts: PERF1 (API P95 ≤ 0.4 s) and PERF2 (first request after sleep ≤ 3 s) could not be measured, and
an outage would be noticed by the family first. The family sends a few MB of requests a month.

## Decision drivers

1. **PERF1, PERF2 measurable** — durations per endpoint, percentiles.
2. **COST1** — 0 ₴ on top of the database.
3. **Outage known in ~30 minutes** without paid alert rules.
4. **No family data in telemetry.**

## Options considered

| Option | Cost per month | Effort | Meets the drivers | Main risk |
| --- | --- | --- | --- | --- |
| **A. Application Insights through the Azure Monitor OpenTelemetry distro, daily cap 0.1 GB; uptime by a free cron-job.org job on `/health`** | 0 ₴ under 5 GB | one package, portal setup | 1 ✅ 2 ✅ 3 ✅ 4 ✅ | data stops for the day at the cap |
| B. App Service built-in metrics and log stream | 0 ₴ | none | 1 ❌ (averages only) 2 ✅ 3 ⚠️ 4 ✅ | no percentiles, no dependencies |
| C. Another vendor (Grafana Cloud, Honeycomb, Sentry) | free tiers | like A plus an account | 1 ✅ 2 ✅ 3 ✅ 4 ⚠️ | data outside Azure |
| D. App Insights standard availability tests | charged per run | portal | 3 ✅ 2 ❌ | breaks COST1 |
| E. Do nothing | 0 ₴ | none | 1 ❌ 3 ❌ | targets unmeasured |

## Decision

**Option A.**

- `BuildingBlocks.Api/Telemetry` adds `Azure.Monitor.OpenTelemetry.AspNetCore` (`UseAzureMonitor()`) only when
  `APPLICATIONINSIGHTS_CONNECTION_STRING` is set, which Azure does when Application Insights is attached. Local runs,
  tests and CI send nothing.
- `/health` requests are not traced (`QuietPaths`).
- Logs written with `[LoggerMessage]` and the Mediator `LoggingBehavior` are exported as they are; no custom metrics.
- No family data: paths, status codes, durations and log messages only; request bodies are never recorded.
- Alerts: a cron-job.org job on `/health` every 15 minutes, e-mail after two failures (outage known within ~30 min); a
  0.1 GB daily cap on the resource. Smart detection e-mails were skipped by the owner (2026-11-28).
- PERF1 and PERF2 are read from the `requests` table (queries in the deploy guide) and written into the quality targets
  with a date.

## Consequences

- **Better:** speed targets measurable; outages known before the family notices.
- **Worse / accepted cost:** one more Azure resource (Application Insights with a Log Analytics workspace); telemetry
  stops at the daily cap until the next day; the `/health` ping uses a little of the 60 CPU minutes a day (and keeps
  the instance warm, which helps PERF2).

## How it is checked

`TelemetryRegistrationTests` (off without the connection string); the deploy guide's queries; the quality-targets table.

## Revisit when

- Data passes 1 GB a month; an alert is needed that the uptime job cannot give (a paid metric alert, about $0.10 a month
  each); the web app needs client-side error tracking.

## History

| Date | Change |
| --- | --- |
| 2026-11-27 | Accepted (review F1, #51). Was backend ADR 0044. |
| 2026-11-28 | Uptime every 15 minutes; smart detection skipped by the owner. |
| 2026-12-01 | Rewritten in the full ADR template; renumbered. |
