# ADR-0052: A deep link opens one record through a query parameter on its list (`?gift=<id>`)

| | |
| --- | --- |
| **Status** | Accepted |
| **Date** | 2026-11-26 |
| **Decided by** | the owner |
| **Area** | web · navigation |
| **Related** | [ADR-0045](0045-section-pages-as-tabs-with-state-in-the-url.md), [ADR-0046](0046-editing-in-dialogs-with-idempotency-and-versions.md), [ADR-0036](0036-notifications-module-and-telegram-webhook.md) |

## Context

The Telegram bot reminds the giver two weeks before a gift's «купити до» date and links to the gift; a to-do made from a
gift links there too. The site has no page per gift: gifts are rows of a list edited in a dialog, and the list state is
in the URL. A link must land on the one gift, from a phone, without a new route.

## Decision drivers

1. **One link shape** for Telegram, to-dos and links shared by hand.
2. **No new route or request.**
3. **Back and reload behave** — the dialog does not reopen.
4. **Feature isolation** — other features link by path, never by import.

## Options considered

| Option | Meets the drivers | Main risk |
| --- | --- | --- |
| **A. `/gifts?gift=<id>`: the list opens that record's dialog, then removes the parameter with `replace`** | 1 ✅ 2 ✅ 3 ✅ 4 ✅ | the record must be in the loaded list |
| B. A detail route `/gifts/:id` | 1 ✅ 2 ❌ 3 ✅ 4 ✅ | a new page and request for each record type |
| C. Link only to the list | 1 ✅ 2 ✅ 3 ✅ 4 ✅ | the person searches for the gift |

## Decision

**Option A.**

- The list page reads `?gift=<id>`, waits for its data, opens the edit dialog and removes the parameter with `replace`.
- A link that lands on the wrong tab moves to the tab holding the record (`/gifts` → `/gifts/archive?gift=<id>`); a
  missing record is dropped with a short message.
- The decision is a pure, tested function (`resolveGiftLink`); the hook wires it to the router.
- Other features and the bot link by plain path.

## Consequences

- **Better:** every link source works the same way, with no new route and no extra request.
- **Worse / accepted cost:** the record must be in the loaded list; a paged list (to-dos) needs a read by id first.

## How it is checked

`resolveGiftLink` unit tests; gifts page tests.

## Revisit when

- A paged section needs deep links (add a read by id, keep the same parameter style).

## History

| Date | Change |
| --- | --- |
| 2026-11-26 | Accepted. Was web ADR 0013. |
| 2026-12-01 | Rewritten in the full ADR template; renumbered. |
