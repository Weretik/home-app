# ADR-0045: The deploy check reads with its own key; the scheduler key only runs the ticks

| | |
| --- | --- |
| **Status** | Accepted; amends [ADR-0037](0037-google-sign-in-with-server-sessions.md) and [ADR-0035](0035-post-deploy-smoke-reads-every-section.md) |
| **Date** | 2026-11-27 |
| **Decided by** | the owner |
| **Area** | backend · security |
| **Related** | [review F2](../architecture-review/fixes.md#f2-the-scheduler-key-also-reads-every-section), [ADR-0043](0043-external-cron-and-scheduler-heartbeat.md), quality target SEC3 |

## Context

Since sign-in the post-deploy smoke test read every section with the scheduler key: a `GET` with `X-Scheduler-Key`
authenticated as the read-only service `scheduler`. The same key is stored outside GitHub, in the cron-job.org jobs
([ADR-0043](0043-external-cron-and-scheduler-heartbeat.md)). A leak of that outside account therefore exposed all family
data read-only, although the scheduler never needs to read (finding F2 of the
[2026-11-27 review](../architecture-review/2026-11-27-review-before.md); audit note AF-001 of spec identity/001).

## Decision drivers

1. **SEC3** — 0 outside keys can read family data.
2. **The smoke test still reads every section** after a deploy.
3. **Small change** — one setting, one secret, one handler.

## Options considered

| Option | Effort | Meets the drivers | Main risk |
| --- | --- | --- | --- |
| **A. Two keys: the scheduler key only runs ticks; a deploy check key (`GET`/`HEAD` only) held only by GitHub** | ~2 h | 1 ✅ 2 ✅ 3 ✅ | one more secret to set |
| B. A signed-in test member for the smoke test | ~1 day: a Google account and a refresh flow in CI | 1 ✅ 2 ✅ 3 ❌ | a real account in CI |
| C. Keep one key | none | 1 ❌ 2 ✅ 3 ✅ | outside leak reads everything |

## Decision

**Option A.**

- The **scheduler key** (`OutboxTick__Key`, header `X-Scheduler-Key`) only runs `POST /internal/outbox/tick` and
  `POST /internal/notifications/tick`; it authenticates no read.
- The **deploy check key** (`DeployCheck__Key`, header `X-Deploy-Check-Key`) authenticates a `GET` or `HEAD` as the
  read-only service `deploy-check` (scheme `DeployCheckKey`, `DeployCheckKeyAuthenticationHandler`), compared in
  constant time; any other method gets no identity; an empty key turns it off.
- It lives only in the App Service and the GitHub secret `DEPLOY_CHECK_KEY`, never with an outside service.
- The smoke test reads every section with it and checks that the scheduler key gets 401 on a read.

## Consequences

- **Better:** a leaked scheduler key can only run the ticks early, which are idempotent.
- **Worse / accepted cost:** one more secret (`openssl rand -hex 32`, the same value in App Service and GitHub); without
  it the smoke test fails with a clear error.

## How it is checked

`IdentityProtectionApiTests.The_DeployCheckKey_ReadsEverySection` and the scheduler-key 401 check; the deploy's smoke
step.

## Revisit when

- The smoke test needs to write (it should not), or an MCP server or other client needs a service identity: that gets
  its own key and scheme, never this one.

## History

| Date | Change |
| --- | --- |
| 2026-11-27 | Accepted (review F2, #52). Was backend ADR 0045. |
| 2026-11-28 | The owner set `DeployCheck__Key` and `DEPLOY_CHECK_KEY`. |
| 2026-12-01 | Rewritten in the full ADR template; renumbered. |
