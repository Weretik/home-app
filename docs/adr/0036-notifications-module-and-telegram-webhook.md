# ADR-0036: One family Telegram bot in a Notifications module, with a webhook and digests through the outbox

| | |
| --- | --- |
| **Status** | Accepted; the webhook secret derived from the token is [review finding F6](../architecture-review/fixes.md#f6-the-telegram-webhook-secret-is-derived-from-the-bot-token), still open |
| **Date** | 2026-11-26 |
| **Decided by** | the owner |
| **Area** | backend · Notifications module, integration |
| **Related** | [module page](../modules/notifications.md), [spec notifications/001](../specs/backend/notifications/001-telegram-bot/README.md), [ADR-0006](0006-outbox-with-scheduled-tick.md), [ADR-0037](0037-scheduler-github-actions-cron.md), [ADR-0063](0063-web-push-next-to-telegram.md), quality targets COST1, SEC3 |

## Context

The old Apps Script bots reminded the family of to-dos, the shopping list and the budget. With the data on the site, the
owner wants one bot: a weekly and a monthly expenses summary, a morning to-do digest per person plus a shared one, an
evening shopping list and a gift reminder two weeks before its date. The API runs on App Service F1 without Always On:
the process sleeps, so it cannot keep a long-polling loop (`getUpdates`) or an in-process timer. About 5 messages a day.

## Decision drivers

1. **COST1** — no extra service.
2. **Works on a sleeping host.**
3. **Each scheduled message once** — a repeated or parallel tick plans nothing twice.
4. **Fast answers** to commands and buttons (seconds).
5. **Module boundaries** — the bot never reads other modules' tables.

## Options considered

| Option | Cost | Meets the drivers | Main risk |
| --- | --- | --- | --- |
| **A. Webhook for updates; scheduled digests planned by the tick into the outbox; interactive replies sent at once** | 0 ₴ | 1 ✅ 2 ✅ 3 ✅ 4 ✅ 5 ✅ | first update after idle waits for start-up |
| B. Long polling (`getUpdates`) in a background service | 0 ₴ | 1 ✅ 2 ❌ 3 ✅ 4 ✅ 5 ✅ | does not run while F1 sleeps |
| C. Keep the Apps Script bots reading the site's API | 0 ₴ | 1 ✅ 2 ✅ 3 ⚠️ 4 ✅ 5 ⚠️ | a second codebase and an outside key that reads data |
| D. A separate function app for the bot | 0 ₴ in free grants | 1 ✅ 2 ✅ 3 ✅ 4 ✅ 5 ⚠️ | a second deployable |

## Decision

**Option A.**

- Module `Notifications` (schema `notifications`) owns linked chats, deliveries, the webhook and the digest texts. It
  reads other modules only through reader interfaces in their `Contracts` (`ITodosDigest`, `ITodoCompletion`,
  `IGiftsDigest`, `IShoppingDigest`, `IExpensesDigest`).
- Updates arrive by webhook `POST /api/notifications/telegram/webhook`, authenticated by Telegram's `secret_token`
  header, today derived from the bot token (first 32 hex characters of SHA-256 of `webhook:<token>`). It answers 200 to
  every valid request, is hidden from OpenAPI and has no rate limit (called by Telegram).
- The tick sets the webhook itself (`getWebhookInfo`, then `setWebhook` when the url differs).
- Scheduled messages: the tick writes a `deliveries` row with a unique key and an outbox message in one transaction; the
  outbox sends and retries.
- Interactive answers (`/start`, `/today`, «✅» buttons, the site's test message) are sent at once, best effort; the test
  message reports Telegram's refusal as 409 `notifications.telegram_failed`.
- The only secret is `Telegram__BotToken`; without it the module reports "not configured".

## Consequences

- **Better:** no long-running process, nothing to pay.
- **Worse / accepted cost:** delivery is at least once (a duplicate only if saving `sent_at_utc` fails after Telegram
  accepted); the first update after idle waits for start-up while Telegram retries; the schedule is code
  (`DigestSchedule`). One token leak gives both sending as the bot and forging button presses (F6).

## How it is checked

`AuthorizationRulesTests` and `EndpointRulesTests` list the webhook with its reason; digest text tests with a fixed day;
integration tests of planning (the unique key).

## Revisit when

- F6 is fixed (a separate random secret); messages must arrive faster than a tick; a second chat platform is added.

## History

| Date | Change |
| --- | --- |
| 2026-11-26 | Accepted. Was backend ADR 0033. |
| 2026-11-27 | Review F6 recorded the derived secret as a risk, fix later. |
| 2026-12-01 | Rewritten in the full ADR template; renumbered. |
