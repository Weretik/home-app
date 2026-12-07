# Notifications module

The family Telegram bot of the site: a personal morning to-do digest for the family members, a common to-do message,
a reminder to buy a gift two weeks before its date, the evening shopping list, and the weekly and monthly expenses
summaries. It replaces the reminders of the old Apps Script bots. The module was added in
[ADR-0024](../adr/0024-notifications-module-and-telegram-webhook.md) from the specification
[specs/notifications/001-telegram-bot](../specs/backend/notifications/001-telegram-bot/README.md); the scheduler is
[ADR-0025](../adr/0025-scheduler-github-actions-cron.md) and, since GitHub skipped most runs,
[ADR-0043](../adr/0043-external-cron-and-scheduler-heartbeat.md) (cron-job.org first, a heartbeat on the status), chats are linked as
[Notifications design decisions](notifications.md#telegram-chats-are-linked-from-telegram-with-one-tap-not-configured) describes. Since
[ADR-0042](../adr/0042-web-push-next-to-telegram.md) ([specs/notifications/002-web-push](../specs/backend/notifications/002-web-push/README.md))
every digest is also sent as standard Web Push to the devices where either member turned push on; Telegram stays.

Code: [`src/Modules/Notifications`](../../api/src/Modules/Notifications). Schema: `notifications`.

## Model

| Concept | Meaning |
| --- | --- |
| `LinkedChat` | The Telegram chat of one `Audience`: `Vitaliy`, `Maria` (private chats) or `Family` (a group). One chat per audience, one audience per chat. |
| `Delivery` | One planned message on one `Channel` (`Telegram` or `Push`) with a unique key `<kind>:<period>:<audience>` (`push:` in front for push); `sent_at_utc` is set when Telegram or a push service accepted it. |
| `PushSubscription` | A browser's push subscription (endpoint, `p256dh`, `auth`, device label) of `Vitaliy` or `Maria`; the endpoint is unique, so saving it again is an upsert. |
| `DigestKind` | `TodosMorning`, `TodosCommon`, `GiftReminder`, `ShoppingEvening`, `ExpensesWeek`, `ExpensesMonth`. |
| `DigestSchedule` | The windows in Kyiv time (below); the only place the times live. |

## Schedule (Europe/Kyiv, the scheduler calls every 15 minutes)

| Message | When | To |
| --- | --- | --- |
| Personal to-dos: overdue and today's, then shared ones, with «✅» buttons | every day 08:00–11:59 | each linked person |
| Common to-dos: every open task in full; in a private chat only the person's and the shared ones | every day 08:00–11:59 | family group, or every member |
| Gift reminder with the link to the gift | 0–14 days before the gift's buy-by date, 08:00–11:59, once per date | the giver (both for «Разом»), else the group |
| Shopping list by department (only when not empty) | every day 18:00–21:59 | family group, or every member |
| Expenses of the week (Monday–Sunday) and the month so far | Sunday 20:00–23:59 | family group, or every member |
| Full month summary | last day of the month 20:00–23:59, catch-up on the 1st until 11:59 | family group, or every member |

A message with nothing to say (no tasks for today, an empty list) is not sent. A window that no tick hit is skipped. Every keyed tick first records its time (`scheduler_heartbeats`); the status
reports `schedulerSilent` when no tick came for over an hour, and the «Телеграм» page shows it in red.
The personal and the common morning messages leave in the same outbox tick, so their order in Telegram is not
guaranteed. Audit: [notifications/001 audit](../specs/backend/notifications/001-telegram-bot/audit.md).

Push follows the same schedule: personal messages to that person's devices, common ones to every person with a
device (push has no family group), a gift reminder to the giver. A tap on a push opens the page it is about.

## How it works

```mermaid
sequenceDiagram
    participant Cron as GitHub Actions cron
    participant Api as API (Notifications)
    participant Mods as Todos, Gifts, Shopping, Expenses (Contracts)
    participant TG as Telegram
    participant Push as Browser push services
    Cron->>Api: POST /internal/notifications/tick (X-Scheduler-Key)
    Api->>TG: getWebhookInfo / setWebhook (when the url differs)
    Api->>Mods: read only what the due digests need
    Api->>Api: deliveries + outbox messages, one save (unique keys)
    Cron->>Api: POST /internal/outbox/tick
    Api->>TG: sendMessage; deliveries.sent_at_utc
    Api->>Push: POST encrypted push (VAPID) to each device; gone devices deleted
    TG->>Api: POST /api/notifications/telegram/webhook (secret header)
    Api->>TG: answers to /start, /today, /help, «✅»
```

- The module reads other modules only through their `Contracts`: `ITodosDigest`, `ITodoCompletion` (Todos),
  `IGiftsDigest` (Gifts), `IShoppingDigest` (Shopping), `IExpensesDigest` (Expenses); each owner implements its
  interface.
- Texts are built by pure types in `Application/Digests/Texts` (HTML, Ukrainian, ADR-0038) and tested with fixed input and day.
- Push: `PushTexts` turns a planned message into `{ title, body, url, tag }` (plain text, links dropped); the
  `IWebPush` port is implemented in `Infrastructure/Push` with RFC 8291 encryption (`aes128gcm`) and an RFC 8292
  VAPID token, using only `System.Security.Cryptography`. A device the push service answers `404`/`410` for is deleted.
- Commands: `/start` (link; a private chat chooses «Я учасник Б» / «Я учасник А»; a group becomes `Family`), `/today`,
  `/help`. Removing the bot from a group unlinks it.

## HTTP API

Site (`/api/notifications`, tag `Notifications`): `getNotificationsStatus` (`GET /status`),
`unlinkNotificationsChat` (`DELETE /chats/{audience}`), `sendNotificationsTest` (`POST /test`, body `{ audience }`).
The test message is sent at once and stores nothing, so it takes no `Idempotency-Key`.

Push (`/api/notifications/push`): `getPushStatus` (`GET`, configured, public key, the signed-in person's devices),
`savePushSubscription` (`PUT /subscriptions`, an upsert by endpoint, so no `Idempotency-Key` or `If-Match`),
`deletePushSubscription` (`DELETE /subscriptions/{id}`, own devices only), `sendPushTest` (`POST /test`).

Machine (hidden from OpenAPI, no rate limit): `POST /api/notifications/telegram/webhook` (Telegram, header
`X-Telegram-Bot-Api-Secret-Token` derived from the token) and `POST /internal/notifications/tick` (scheduler,
`X-Scheduler-Key`).

## Configuration

| Setting | Where | Meaning |
| --- | --- | --- |
| `Telegram:BotToken` | App Service `Telegram__BotToken` (secret) | the bot from @BotFather; empty = not configured |
| `OutboxTick:Key` | App Service `OutboxTick__Key` (secret) = GitHub secret `SCHEDULER_KEY` | the scheduler key of both ticks |
| `WebPush:PublicKey`, `WebPush:PrivateKey` | App Service `WebPush__PublicKey`, `WebPush__PrivateKey` (the private one is secret) | the VAPID key pair; push is off until both are set |
| `WebPush:Subject` | optional | the VAPID contact; default `Site:Url` |
| `Site:Url` | `appsettings.json` | links in messages (`/gifts?gift=…`, `/todos`, …) |
| `Notifications:ApiUrl` | optional | webhook base url; default `https://{WEBSITE_HOSTNAME}` set by App Service |

## Database

| Table | Columns |
| --- | --- |
| `linked_chats` | `id`, `audience` (unique), `chat_id` (unique), `title`, `linked_at_utc` |
| `deliveries` | `id`, `key` (unique), `channel` (`Telegram` default, `Push`), `kind`, `audience`, `chat_id` (0 for push), `created_at_utc`, `sent_at_utc` |
| `push_subscriptions` | `id`, `person`, `endpoint` (unique), `p256dh`, `auth`, `device`, `created_at_utc`, `last_seen_at_utc` |
| `outbox_messages` | the shared outbox table |

## Tests

- Unit (`tests/UnitTests/Notifications`): schedule windows and period keys, routing, the planner, every text; push:
  the RFC 8291 example, a round trip, the VAPID token, the sender's answers, push texts.
- Integration (`tests/IntegrationTests/Api/Notifications`): status, unlink, test send, webhook secret, linking from
  updates, a tick that plans once, the gift ↔ to-do flow through the outbox; push devices per person, push planned once and sent by the outbox, gone
  devices removed, push without keys.
- Architecture: the module is found by folder and checked like every other one.

## Design decisions

Choices that shape only this part of the system. Decisions that cross modules or are hard to reverse are
[architecture decision records](../adr/README.md).

### Telegram chats are linked from Telegram with one tap, not configured

*Decided 2026-11-26; was ADR-0039 before the ADR log was trimmed on 2026-12-01.*

The bot must know which chat is member A's, which is member B's and which is the family group. The old bots kept a
`USERS` JSON with Telegram ids in Apps Script properties, which had to be found (`/id`) and typed by hand; one member's
id was never filled in. The site had no sign-in yet.

**Options weighed:**

- A. `/start` in a private chat asks «Хто ви?»; a tap links a free audience slot; a group links as `Family` (chosen): whoever taps first takes a free slot
- B. Chat ids in App Service settings: ids found and typed by hand
- C. A link code shown on the site, sent to the bot: more steps; needed sign-in, which did not exist

**Decision:**

- `notifications.linked_chats` holds at most one chat per audience (member A, member B, `Family`), each chat once
  (unique indexes).
- In a private chat `/start` asks who you are with two buttons; a tap links the chat when that audience is free. Adding
  the bot to a group, or `/start` there, links it as `Family` when free. A taken slot is refused with a pointer to the
  site.
- The site lists the linked chats and can unlink one («Відв'язати»).

**Consequences:**

- **Better:** no chat ids in settings; linking takes one tap.
- **Worse / accepted cost:** whoever taps first takes a free slot. The family links right after the deploy and the site
  shows every link, so a wrong one is visible; the site itself is closed to strangers since
  [ADR-0037](../adr/0037-google-sign-in-with-server-sessions.md).

**Revisit when:**

- A third family member or a second group is needed (more audiences), or someone outside the family finds the bot and
  takes a slot (then a link code from the signed-in site, option C).
