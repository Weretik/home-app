# ADR-0042: Web Push with VAPID next to Telegram, sent by the API itself

| | |
| --- | --- |
| **Status** | Accepted |
| **Date** | 2026-11-27 |
| **Decided by** | the owner |
| **Area** | backend · Notifications module, integration |
| **Related** | [spec notifications/002](../specs/backend/notifications/002-web-push/README.md), [ADR-0024](0024-notifications-module-and-telegram-webhook.md), [ADR-0047](0047-service-worker-with-update-prompt.md), [ADR-0048](0048-offline-cache-and-queued-writes.md), quality targets COST1, SEC3 |

## Context

The site became an installable PWA ([ADR-0047](0047-service-worker-with-update-prompt.md),
[ADR-0048](0048-offline-cache-and-queued-writes.md)). The owner asked that everything the Telegram bot sends also
arrives as a push notification, while Telegram keeps working. Everything must stay free, and the API runs on App
Service F1 without background threads. About 5 messages a day to two or three devices.

## Decision drivers

1. **COST1** — no paid service.
2. **SEC3** — no outside account or key that could read family data.
3. **Each message once per channel** — the existing delivery keys hold.
4. **Few dependencies** — no SDK in the web app.

## Options considered

| Option | Cost | Meets the drivers | Main risk |
| --- | --- | --- | --- |
| **A. Standard Web Push (RFC 8030, RFC 8291 `aes128gcm`, RFC 8292 VAPID), encryption with `System.Security.Cryptography` only** | 0 ₴ | 1 ✅ 2 ✅ 3 ✅ 4 ✅ | own crypto code (tested against the RFC example) |
| B. Firebase Cloud Messaging | 0 ₴ | 1 ✅ 2 ⚠️ (a Google project and a service-account secret) 3 ✅ 4 ❌ (Firebase SDK) | another account and SDK |
| C. A push service (OneSignal, Pusher Beams) | free tiers, then paid | 1 ⚠️ 2 ❌ 3 ✅ 4 ❌ | message texts pass a third party |
| D. A NuGet `WebPush` package | 0 ₴ | 1 ✅ 2 ✅ 3 ✅ 4 ⚠️ | an unmaintained package |

## Decision

**Option A.**

- The API posts to each subscription's endpoint itself; the RFC 8291 encryption and the ES256 VAPID token use only
  `System.Security.Cryptography`, checked against the RFC 8291 example.
- One VAPID key pair in `WebPush__PublicKey` and `WebPush__PrivateKey`; the browser gets the public key from
  `GET /api/notifications/push`. Push is off until both are set.
- A subscription belongs to the signed-in person (`ICurrentMember`), is unique by endpoint and is saved by an upsert
  (`PUT`), so the page saves it on every start without an `Idempotency-Key`.
- The tick plans every digest per channel: a `Delivery` with `channel` and its own key (`push:` + the Telegram key) plus
  its outbox message, in one save. Push has no family group: shared messages go to every person with a device.
- The outbox handler pushes to every device of the person, deletes devices reported gone (404/410), and retries only
  when no device accepted.

## Consequences

- **Better:** free (payload under 4 KB, text cut to 1 000 characters); no third party sees the texts in clear.
- **Worse / accepted cost:** on iPhone push works only in the app added to the home screen (iOS 16.4+); rotating the
  key pair invalidates every subscription; a partial failure does not retry the refused device.
- Turning Telegram off later is a routing change only.

## How it is checked

`WebPushClientTests` (RFC 8291 test vector), planning integration tests per channel.

## Revisit when

- Telegram is turned off, or the family needs rich notifications (actions, images).

## History

| Date | Change |
| --- | --- |
| 2026-11-27 | Accepted. Was backend ADR 0042. |
| 2026-12-01 | Rewritten in the full ADR template; renumbered. |
