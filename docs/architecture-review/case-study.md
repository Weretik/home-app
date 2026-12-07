# Case study: reviewing a family site

home-app is a private family site. It replaced their Google Sheets and Telegram bots for
expenses, the shopping list, to-dos, gifts and notes. It is small, but it holds the family's finances and personal
notes, and it is built like a real product. This page shows two reviews of it, on 27 and 29 November 2026: what was
found, what was fixed and how things stand now.

## The system

- **Backend:** a modular monolith on .NET 10 with Minimal API, EF Core and PostgreSQL. It has 7 modules: Identity,
  Expenses, Shopping, Gifts, Todos, Notes and Notifications. Each module has five layers and its own database schema.
- **Frontend:** React with Vite, an offline copy in IndexedDB and a queue for writes made without internet. Its typed
  client is generated from the API's OpenAPI document.
- **Hosting:** Azure App Service and Static Web Apps on free plans. A free external scheduler calls the API every 15
  minutes for the Telegram bot, Web Push and the outbox.
- **Users:** the family members, under one request a second. One developer.

## How I reviewed it

1. **Targets first.** Before looking at the code, I set the order of importance: security, offline use,
   cost, ease of change, speed. Then I confirmed 11 quality targets in numbers, for example "an expense recorded
   offline is sent within one minute, exactly once" and "0 outside keys can read family data".
2. **27 November: baseline review.** Every target was marked met, partly met, missed or not measurable, with evidence
   from the code. Every finding got a severity and a priority score: (impact + likelihood) × (6 − cost).
3. **I decided.** For each finding I chose to fix it now, fix it later or accept the risk. Accepted risks are
   written down with the conditions that would reopen them.
4. **One pull request per finding.** Each came with tests, docs and an ADR when the decision lasts.
5. **29 November: the same review again**, against the same targets, to compare before and after.

## Before → after: the targets

| Target | 27 Nov | 29 Nov |
| --- | --- | --- |
| Every request without a session gets 401 | ✅ | ✅ |
| A stolen session token stops working in limited time | ⚠️ A session lived as long as it was used | ✅ At most 90 days from sign-in, plus "sign out everywhere" |
| 0 outside keys can read family data | ❌ The scheduler's key also read every section | ⚠️ The scheduler's key runs jobs only. The keys kept in CI are an accepted risk |
| The shopping list and to-dos work offline | ✅ | ✅ |
| An expense recorded offline is not lost | ❌ It was not saved | ✅ Queued and sent once when the network is back (in tests; the phone check is pending) |
| Hosting costs nothing | ✅ | ✅ Including telemetry, under the free tier with a daily cap |
| API P95 ≤ 0.4 s, first request after sleep ≤ 3 s | ❓ No telemetry | ❓ Telemetry is on; the values are the next thing to read |
| A broken architecture rule fails CI | ✅ | ✅ With more rules checked |

**In total:** 6 of 11 targets met before, 8 of 11 after. None are missed now. Two are measurable but not read yet,
and one is partly met because of a risk I accepted.

## Before → after: the findings

| Found | What was done | Now |
| --- | --- | --- |
| No telemetry and no alerts. Speed could not be measured, and an outage would be noticed by the users first | OpenTelemetry to Application Insights with a daily cap, and a free uptime check on `/health` every 15 minutes ([ADR-0044](../adr/0044-telemetry-in-application-insights.md)) | ✅ Fixed |
| The scheduler's key, held by an outside service, could also read every section | Two keys: the scheduler's key only runs jobs. A separate read-only key for the check after each deploy stays in CI ([ADR-0045](../adr/0045-separate-deploy-check-key.md)) | ✅ Fixed |
| The database key with full rights is kept in CI for migrations | I accepted the risk: a family site, and only I can merge. It reopens if a third person gets access | Accepted, with a trigger to revisit |
| An expense recorded without internet was lost | The expense form uses the same offline queue as the shopping list, with an idempotency key, so a repeat does not create a second expense | ✅ Fixed |
| A stolen session token in regular use never expired | A session ends 90 days after sign-in at the latest, and one action signs out every device ([ADR-0049](../adr/0049-session-max-age-and-sign-out-everywhere.md)) | ✅ Fixed. A Content Security Policy is planned |
| The Telegram webhook secret was derived from the bot token | A separate random secret | Planned, low risk |
| The domain-model rules were not used: ids were raw `Guid`s, values were record classes, aggregate roots were not checked | A typed id for every entity, value objects as `readonly record struct`, and architecture tests for all three ([ADR-0050](../adr/0050-typed-ids-for-every-entity.md), [ADR-0051](../adr/0051-value-objects-and-checked-aggregate-roots.md)) | ✅ Fixed |
| The module map and the agent instructions were out of date | Refreshed | ✅ Fixed |

## What the new tests found

The aggregate-root tests found a real gap on their first run. The scheduler's heartbeat, the row that remembers when
the scheduler last called, was stored with an `int` key, outside the entity rules. Changing that key in place would
have broken the running release during the deploy, because a migration runs before the new code starts. So it moved
in two steps: first a new table with the right key and the last value copied over, and in the next release the old
table was removed. The same review also found a domain type returned over HTTP. It was replaced with a read record
of the same shape.

## In numbers

| What | 27 Nov | 29 Nov |
| --- | --- | --- |
| Targets met | 6 of 11 | 8 of 11 |
| Architecture test methods | 56 | 66 |
| Backend architecture decisions (ADRs) | 43 | 48 (53 architecture decisions for the whole repository since [ADR-0053](../adr/0053-one-adr-series-in-the-full-template.md)) |
| Entities with their own typed id | 0 of 24 | 25 of 25 |
| Running cost | 0 ₴ on top of the database | 0 ₴ on top of the database |

## Next steps

1. Read P95 and the first request after sleep in Application Insights, and write them into the targets.
2. Check an offline expense and the shopping list on a phone in airplane mode.
3. Add a Content Security Policy and a random Telegram webhook secret.
4. Take the waiting dependency updates one by one, minor versions first.
5. Build the next feature on top of this: an MCP server, so an AI assistant can read and add to the family data
   with the same rules.

## What this gave the family

- **Nothing is lost offline.** An expense written down in a shop with no signal now arrives once when the phone is
  back online.
- **A leaked key does less harm.** The outside scheduler can no longer read the family's data, and a stolen session
  stops working within 90 days at most, or at once with "sign out everywhere".
- **Problems are seen before the family notices them.** Errors and slow requests show up in telemetry, and an
  outage triggers an alert.
- **Safer changes.** More rules are checked by CI, so the next feature cannot quietly break them.
