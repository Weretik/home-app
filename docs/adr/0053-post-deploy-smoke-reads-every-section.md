# ADR-0053: Tests use real-format secrets, outside clients run for real, and the deploy reads every section

| | |
| --- | --- |
| **Status** | Accepted; amended by [ADR-0057](0057-google-sign-in-with-server-sessions.md) and [ADR-0066](0066-separate-deploy-check-key.md) (how the smoke test signs in) |
| **Date** | 2026-11-27 |
| **Decided by** | the owner |
| **Area** | repository · testing, delivery |
| **Related** | [ADR-0019](0019-migrations-as-bundles-in-deploy.md), [deploy.md](../deploy.md), quality targets MOD2, SEC3 |

## Context

The Telegram bot (#23) passed unit, architecture and integration tests and its deploy went green, yet the «Телеграм»
page answered 500 in production. A BotFather token has a colon (`123456:ABC…`); the client built the relative url
`bot123456:ABC…/getMe`, which .NET reads as an absolute uri with the scheme `bot123456`, and `HttpClient` refused it
(fixed in #24). Three gaps let it through:

1. Unit tests used a made-up token without a colon.
2. Integration tests replaced the whole Telegram client with a fake, so the code that builds the request never ran.
3. The post-deploy smoke test only called `/health`, which proves the app and the database are up, not that a section
   loads.

## Decision drivers

1. **A broken section turns the deploy red within minutes**, not when the family opens it.
2. **Tests run the code as production does**, including request building.
3. **The smoke test changes nothing** in production.
4. **SEC3** — the key the smoke test uses can only read.

## Options considered

| Option | Effort | Meets the drivers | Main risk |
| --- | --- | --- | --- |
| **A. Real-format secrets in tests; real clients with only the network stubbed; the deploy reads the first endpoint of every section** | ~0.5 day | 1 ✅ 2 ✅ 3 ✅ 4 ✅ (own read-only key since ADR-0066) | the list of endpoints is kept by hand |
| B. Only fix the bug and add one test | ~1 h | 1 ❌ 2 ⚠️ 3 ✅ 4 ✅ | the next gap of the same kind |
| C. End-to-end browser tests against production after deploy | ~2 days, a test account | 1 ✅ 2 ✅ 3 ⚠️ 4 ⚠️ | a signed-in test user in production |

## Decision

**Option A.**

- **Secrets in tests have the real format** of the issuing service (a Telegram token is `<digits>:<35 characters>`); a
  format that changes parsing is a test case of its own.
- **An outside client is tested as it runs in production:** the real client class and its `HttpClient` registration,
  with only the network replaced by a stub that records request urls (`NotificationsTelegramHttpTests`). A fake of the
  whole client is fine for testing callers, but does not count as a test of the client.
- **The deploy smoke test reads every section:** after `/health` reports the new commit, the API workflow calls each
  section's first read (`/api/system/status`, expenses summary and budget, shopping, gifts and to-dos summaries, notes,
  `/api/notifications/status`) and fails on anything but 200. A new section adds its endpoint in the same change.
- Since sign-in the smoke test sends `X-Deploy-Check-Key` (GitHub secret `DEPLOY_CHECK_KEY` = App Service
  `DeployCheck__Key`), which reads as the read-only service `deploy-check` (`GET`/`HEAD` only). A last step checks that
  the API answers 401 without a session, that the scheduler key gets 401 on a read, and that sign-in is configured.

## Consequences

- **Better:** a bad setting, a missing migration or an outside call that throws turns the deploy red at once.
- **Worse / accepted cost:** the smoke test cannot roll back by itself (the fix goes through a pull request); the
  endpoint list in `.github/workflows/api.yml` is kept by hand, and forgetting a section is a review finding.

## How it is checked

The `smoke` step of the deploy job; `IdentityProtectionApiTests` (every read needs a session, the deploy check key reads
every section listed in the contract).

## Revisit when

- Deployment slots become available (then smoke-test the slot before the swap).

## History

| Date | Change |
| --- | --- |
| 2026-11-27 | Accepted. Was repository ADR 0005. |
| 2026-11-27 | Amended: reads with the scheduler key after sign-in (ADR-0057), then with its own deploy check key (ADR-0066). |
| 2026-12-01 | Rewritten in the full ADR template; renumbered. |
