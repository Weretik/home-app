# ADR-0011: Writes and sign-in are rate limited per client address by the built-in limiter

| | |
| --- | --- |
| **Status** | Accepted |
| **Date** | 2026-11-17 |
| **Decided by** | the owner |
| **Area** | backend · security |
| **Related** | [ADR-0057](0057-google-sign-in-with-server-sessions.md), [ADR-0013](0013-azure-free-hosting.md), quality targets SEC1, COST1 |

## Context

Before sign-in existed, the writes were open to anyone who found the address; since [ADR-0057](0057-google-sign-in-with-server-sessions.md)
every write needs a session, but the sign-in endpoint itself is anonymous and the free App Service has 60 CPU minutes a
day. A loop of requests from one client could use up the day's CPU or guess at sign-in. There is no gateway or CDN in
front of the free App Service, so the API must protect itself. The family sends far less than one request a second.

## Decision drivers

1. **SEC1** — nobody outside the family gets in, including by repeated attempts.
2. **COST1** — no paid gateway (Azure Front Door, API Management).
3. **No false blocks** — normal use, including a burst of offline-queued writes, is never limited.
4. **Tunable without code** — limits are configuration.

## Options considered

| Option | Cost per month | Meets the drivers | Main risk |
| --- | --- | --- | --- |
| **A. ASP.NET Core rate limiter: named fixed-window policies per client IP, opted into per endpoint** | 0 ₴ | 1 ✅ 2 ✅ 3 ✅ 4 ✅ | counters in memory, per instance |
| B. Azure Front Door / API Management in front | Front Door Standard ~$35 | 1 ✅ 2 ❌ 3 ✅ 4 ✅ | cost |
| C. Cloudflare in front of a custom domain | 0 ₴, but needs a domain | 1 ✅ 2 ⚠️ 3 ✅ 4 ✅ | a domain and DNS to manage |
| D. No limits | 0 ₴ | 1 ⚠️ 2 ✅ 3 ✅ 4 ✅ | CPU quota can be burnt by one client |

## Decision

**Option A.** `AddRateLimiter`/`UseRateLimiter` with the policies in `BuildingBlocks.Api/RateLimiting/RateLimitPolicies`:

- `public-write` — every write endpoint (64 today): 60 requests a minute per client address in production
  (`appsettings.json`; the code default is 10).
- `sign-in` — 5 attempts a minute per client address.

Each policy is a fixed window per client IP, no queue; limits are configuration (`RateLimiting:<Policy>:PermitLimit`,
`:WindowSeconds`). A rejected request answers `429` with `Retry-After` and a problem body `code: too_many_requests`.
Reads are not limited. Behind a proxy the client address comes from `X-Forwarded-For` (`ForwardedHeaders` section).

## Consequences

- **Better:** one client cannot burn the CPU quota or guess quickly; no extra service.
- **Worse / accepted cost:** counters live in memory; with several instances each counts on its own (F1 has one).
- **Follow-up:** every new write must opt in and list `429`.

## How it is checked

`EndpointRulesTests.Every_Write_OptsIntoARateLimit`, `OpenApiDocumentTests.Every_Write_IsRateLimited_AndLists429`.

## Revisit when

- The API scales to more than one instance, or gets a custom domain behind a CDN that can limit at the edge.

## History

| Date | Change |
| --- | --- |
| 2026-11-17 | Accepted (from the template, with an orders example and 10 a minute). Was backend ADR 0012. |
| 2026-12-01 | Rewritten in the full ADR template with this project's policies and limits; renumbered. |
