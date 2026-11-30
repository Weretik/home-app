# Fixes after the review of 2026-11-27

One section per finding of the [review before](2026-11-27-review-before.md), in the order the owner chose. Each
names the score, the options, the choice, what the pull request changed and what now checks it. The result is in the
[review after](2026-11-29-review-after.md).

Priority = (impact + likelihood) × (6 − cost), each scored 1–5.

## F8. The module map and the agent instructions are stale

- **Score:** low impact, fixed together with the review.
- **Change:** [#48](https://github.com/Weretik/home-app/pull/48) refreshed the module map and `AGENTS.md`, confirmed
  the [quality targets](../architecture/quality-targets.md) in numbers and added the baseline review.

## F1. No telemetry and no alerts

- **Score:** impact 3, likelihood 5, cost 2 → 32. Speed targets could not be measured, and an outage would be noticed
  by the family first.
- **Options:** Application Insights through OpenTelemetry with a daily cap; App Service built-in metrics only; another vendor (Grafana Cloud, Honeycomb, Sentry).
- **Choice:** Application Insights, free under 5 GB a month, with a 0.1 GB daily cap, plus a free uptime job on
  `/health` every 15 minutes at cron-job.org ([ADR 0044](../decisions/backend/0044-telemetry-in-application-insights.md)).
  Smart detection e-mails were skipped: the uptime job covers outages.
- **Change:** [#51](https://github.com/Weretik/home-app/pull/51), `TelemetryRegistration.UseAzureMonitor`; telemetry is off
  without the connection string.

## F2. The scheduler key also reads every section

- **Score:** impact 4, likelihood 2, cost 1 → 30. The key held by an outside service (cron-job.org) could read all
  family data, because the post-deploy smoke check used it.
- **Options:** two keys; a signed-in test member for the smoke check; keep one key.
- **Choice:** two keys. The scheduler key only runs the ticks; a separate read-only deploy check key stays in GitHub
  ([ADR 0045](../decisions/backend/0045-separate-deploy-check-key.md)).
- **Change:** [#52](https://github.com/Weretik/home-app/pull/52), `DeployCheckKeyAuthenticationHandler` (`GET`/`HEAD` only).
  The owner set `DeployCheck__Key` in the App Service and `DEPLOY_CHECK_KEY` in GitHub.

## F3. A full-rights database key in CI, no required approval

- **Score:** impact 5, likelihood 1, cost 1 → 30.
- **Options:** a required approval for the `production` environment and a migrations-only database role; accept.
- **Choice:** risk accepted on 2026-11-28: one approval click per deploy and a second database role are not worth it
  for a family site, and only the owner can merge to `main`. Revisit when a third person gets write access to the
  repository or the hosting, or when the database holds data that cannot be re-entered.
- **Change:** [#53](https://github.com/Weretik/home-app/pull/53) recorded the decision.

## F4. An expense recorded offline is lost

- **Score:** impact 3, likelihood 4, cost 2 → 28.
- **Choice:** reuse the offline queue that the shopping list and to-dos already use, with one `Idempotency-Key` per
  queued entry ([web SDD expenses/007](../specs/web/expenses/007-offline-expense-add/README.md)).
- **Change:** [#54](https://github.com/Weretik/home-app/pull/54): the expense form queues the write, shows it as «Очікують
  мережі» and sends it once when the network is back. The manual check on a phone is still to do.

## F5. A session never ends while it is used; no "sign out everywhere"; no CSP

- **Score:** impact 4, likelihood 2, cost 2 → 24.
- **Choice:** a 90-day cap from sign-in on top of the 30-day sliding expiry, and "sign out everywhere"
  ([ADR 0046](../decisions/backend/0046-session-max-age-and-sign-out-everywhere.md)). The Content Security Policy later.
- **Change:** [#55](https://github.com/Weretik/home-app/pull/55), `Session.MaxAge`, `SignOutEverywhereEndpoint` and the
  button on the profile page.

## F6. The Telegram webhook secret is derived from the bot token

- **Score:** impact 3, likelihood 1, cost 1 → 20.
- **Choice:** a separate random secret, later. Still open.

## F7. The domain-model rules are not used

- **Score:** impact 2, likelihood 3, cost 2 → 20. Ids were plain `Guid`s, value objects were record classes, and
  nothing checked the aggregate roots.
- **Choice:** all modules at once ([ADR 0047](../decisions/backend/0047-typed-ids-for-every-entity.md),
  [ADR 0048](../decisions/backend/0048-value-objects-and-checked-aggregate-roots.md)).
- **Change:**
  - [#56](https://github.com/Weretik/home-app/pull/56): a `readonly record struct` id for every entity, no bare `Guid` in
    the Domain, mapped to the same `uuid` columns, so no migration.
  - [#58](https://github.com/Weretik/home-app/pull/58): value objects as `readonly record struct`, and tests for
    aggregate roots. The tests found the scheduler heartbeat stored outside the entity rules; it moved to a new table
    with a typed id, and [#59](https://github.com/Weretik/home-app/pull/59) dropped the old table in the next release
    (add first, remove later).
- **Checked by:** `TypedIdTests`, `ValueObjectTests` and `AggregateRootTests` in `api/tests/ArchitectureTests/DomainModel`.
