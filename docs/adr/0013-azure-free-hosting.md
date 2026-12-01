# ADR-0013: Host the API on App Service F1 and the web app on Static Web Apps Free

| | |
| --- | --- |
| **Status** | Accepted |
| **Date** | 2026-11-26 |
| **Decided by** | the owner |
| **Area** | repository · hosting |
| **Related** | [ADR-0014](0014-postgres-at-hosting-provider.md), [ADR-0006](0006-outbox-with-scheduled-tick.md), [ADR-0064](0064-external-cron-and-scheduler-heartbeat.md), [deploy.md](../deploy.md), quality targets COST1, PERF2 |

## Context

The site serves a family: under 1 request per second, a few MB of data a month. The database is already paid for
([ADR-0014](0014-postgres-at-hosting-provider.md)); the owner does not want to pay anything more. The owner also wants
to learn Azure, which his work projects do not use (they run on Google Cloud). The API is .NET 10; the web app is a
static build.

## Decision drivers

1. **COST1** — 0 ₴ a month on top of the database.
2. **PERF2** — the first request after idle answers in ≤ 3 s.
3. **No stored passwords** — deploy from GitHub Actions with short-lived credentials.
4. **Portable** — no lock-in beyond a config file.

## Options considered

| Option | Cost per month | Cold start | Meets the drivers | Main risk |
| --- | --- | --- | --- | --- |
| **A. Azure App Service F1 (Linux) + Static Web Apps Free** | 0 ₴ | sleeps after ~20 min idle; first request 1–3 s | 1 ✅ 2 ⚠️ 3 ✅ (OIDC) 4 ✅ | 60 CPU minutes a day, 1 GB RAM, no always-on, no slots |
| B. App Service B1 | ~$13 (~540 ₴) | none (always-on) | 1 ❌ 2 ✅ 3 ✅ 4 ✅ | cost |
| C. Google Cloud Run + Firebase Hosting | 0 ₴ in the free tier | 2–5 s for .NET | 1 ✅ 2 ⚠️ 3 ✅ 4 ✅ | no Azure practice, which the owner wanted |
| D. Render / Fly.io free tier | 0 ₴ | Render free sleeps, ~30 s cold start | 1 ✅ 2 ❌ 3 ⚠️ 4 ✅ | slow cold start, limits change often |
| E. The existing hosting provider (adm.tools) | in the plan | none | 1 ✅ 2 ✅ 3 ❌ 4 ⚠️ | no .NET 10 runtime management, deploy by FTP/SSH |

## Decision

**Option A.**

- API: App Service F1 Linux `vitaliy-home-api` (Poland Central), .NET 10.
- Web: Static Web App Free `home-web`.
- Deploy from GitHub Actions: the API through OIDC (`azure/login`, no passwords or publish profiles), the web app
  through the Static Web Apps deployment token.
- The web app calls the API by its full address (`VITE_API_URL`); the API allows the web origin through CORS (a free
  Static Web App cannot link a separate App Service as its backend).
- Secrets: App Service settings and GitHub Actions secrets; locally `dotnet user-secrets`.

A meets the cost driver that B fails; C would also work, but the owner chose Azure to learn it. The cold start of A is
accepted and measured ([ADR-0065](0065-telemetry-in-application-insights.md)).

## Consequences

- **Better:** nothing to pay; deploy without stored passwords.
- **Worse / accepted cost:** a cold start after idle; a daily CPU limit (60 minutes); no deployment slots, so a deploy
  restarts the app; no always-on, so background work needs an outside clock ([ADR-0006](0006-outbox-with-scheduled-tick.md),
  [ADR-0064](0064-external-cron-and-scheduler-heartbeat.md)). The scheduler pings every 15 minutes keep it warm during
  most of the day.
- **Portable:** the web app uses nothing Azure-specific except `staticwebapp.config.json`.

## How it is checked

COST1 in the monthly Azure bill; PERF2 from Application Insights; the deploy workflows.

## Revisit when

- The daily CPU limit is hit, PERF2 is missed in measurements, or a feature needs always-on (then B1, about $13 a
  month, or Cloud Run).

## History

| Date | Change |
| --- | --- |
| 2026-11-26 | Accepted. Was repository ADR 0002. |
| 2026-12-01 | Rewritten in the full ADR template with context, drivers and options; renumbered. |
