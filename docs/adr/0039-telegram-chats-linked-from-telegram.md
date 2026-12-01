# ADR-0039: Telegram chats are linked from Telegram with one tap, not configured

| | |
| --- | --- |
| **Status** | Accepted |
| **Date** | 2026-11-26 |
| **Decided by** | the owner |
| **Area** | backend · Notifications module |
| **Related** | [ADR-0036](0036-notifications-module-and-telegram-webhook.md), [ADR-0057](0057-google-sign-in-with-server-sessions.md), quality target SEC1 |

## Context

The bot must know which chat is member A's, which is member B's and which is the family group. The old bots kept a
`USERS` JSON with Telegram ids in Apps Script properties, which had to be found (`/id`) and typed by hand; one member's
id was never filled in. The site had no sign-in yet.

## Decision drivers

1. **No ids typed by hand.**
2. **One tap per person.**
3. **A wrong link is visible and undone on the site.**

## Options considered

| Option | Meets the drivers | Main risk |
| --- | --- | --- |
| **A. `/start` in a private chat asks «Хто ви?»; a tap links a free audience slot; a group links as `Family`** | 1 ✅ 2 ✅ 3 ✅ | whoever taps first takes a free slot |
| B. Chat ids in App Service settings | 1 ❌ 2 ❌ 3 ⚠️ | ids found and typed by hand |
| C. A link code shown on the site, sent to the bot | 1 ✅ 2 ⚠️ 3 ✅ | more steps; needed sign-in, which did not exist |

## Decision

**Option A.**

- `notifications.linked_chats` holds at most one chat per audience (member A, member B, `Family`), each chat once
  (unique indexes).
- In a private chat `/start` asks who you are with two buttons; a tap links the chat when that audience is free. Adding
  the bot to a group, or `/start` there, links it as `Family` when free. A taken slot is refused with a pointer to the
  site.
- The site lists the linked chats and can unlink one («Відв'язати»).

## Consequences

- **Better:** no chat ids in settings; linking takes one tap.
- **Worse / accepted cost:** whoever taps first takes a free slot. The family links right after the deploy and the site
  shows every link, so a wrong one is visible; the site itself is closed to strangers since
  [ADR-0057](0057-google-sign-in-with-server-sessions.md).

## How it is checked

Unit tests of `ChatLinking`; the unique indexes on `linked_chats`.

## Revisit when

- A third family member or a second group is needed (more audiences), or someone outside the family finds the bot and
  takes a slot (then a link code from the signed-in site, option C).

## History

| Date | Change |
| --- | --- |
| 2026-11-26 | Accepted. Was backend ADR 0036. |
| 2026-12-01 | Rewritten in the full ADR template; renumbered. |
