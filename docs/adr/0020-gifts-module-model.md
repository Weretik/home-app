# ADR-0020: Gift ideas get their own Gifts module with a `Gift` aggregate

| | |
| --- | --- |
| **Status** | Accepted |
| **Date** | 2026-11-26 |
| **Decided by** | the owner |
| **Area** | backend · Gifts module |
| **Related** | [module page](../modules/gifts.md), [spec gifts/001](../specs/backend/gifts/001-gifts-module/README.md), [ADR-0002](0002-module-projects-and-contracts.md), [ADR-0005](0005-schema-per-module.md), Gifts design decisions–Gifts design decisions |

## Context

The family keeps gift ideas in the Google Sheet «🎁 Список подарков» (fed by a Telegram bot): for whom, what, category,
priority, price, link, more links in the notes, an occasion and a «Куплено» mark. It is the next sheet to move. A gift
idea is a wish with its own life cycle, categories and reference data (sizes); Expenses records money already spent.
Volume: a few hundred gifts at most.

## Decision drivers

1. **Independent change** — the wishlist grows (reminders, archive) without touching the budget.
2. **MOD1** — a new section by the module recipe.
3. **Importable** — fixed table names so a one-time SQL import can write into them.

## Options considered

| Option | Meets the drivers | Main risk |
| --- | --- | --- |
| **A. A new module `Gifts` with its own schema** | 1 ✅ 2 ✅ 3 ✅ | five more projects |
| B. Grow the Expenses module | 1 ❌ 2 ⚠️ 3 ✅ | unrelated data and categories in one schema |
| C. One generic "lists" module for shopping, to-dos and gifts | 1 ❌ 2 ⚠️ 3 ⚠️ | the three share almost no rules |

## Decision

**Option A.**

- Module `Gifts`, five projects, schema `gifts`, history `gifts.__ef_migrations_history`. `Gifts.Contracts` started
  empty (later it carries `GiftPurchasePlanned` for Todos, [ADR-0026](0026-integration-events-through-the-outbox.md)).
- `Gift` is the root: recipient (member A, member B or together), name, category, priority (`High`, `Normal`,
  `Someday`), optional price (`numeric(12,2)`, `null` = unknown), optional absolute `http`/`https` link, occasion and its
  date, notes, status (`Wanted`, `Gifted`, `Dropped`), `gifted_on`, creation time; its variants are part of it
  ([Gifts design decisions](../modules/gifts.md#gift-variants-are-part-of-the-gift-and-are-replaced-as-a-whole-on-each-edit)).
- Enums are stored as names (`varchar(16)`), so the data reads without the code and the import SQL can write them.
- Fixed table names: `gifts.categories`, `gifts.gifts`, `gifts.gift_variants`, `gifts.details`, `gifts.create_requests`.
- Writes: `Idempotency-Key` on creates, `xmin` in `If-Match` on edits and the status change, `PublicWrite` limit.
- The home summary is computed on every request (per-recipient counts and sums, top `High` wanted gifts, upcoming
  occasions, details). Lists are not paged (a few hundred rows).

## Consequences

- **Better:** the wishlist grows without touching Expenses; "together" is a third recipient, so lists, filters and
  summaries need no special case.
- **Worse / accepted cost:** prices are wishes, so the summary's sums are estimates and never feed the budget; unpaged
  lists are a deliberate limit.

## How it is checked

`ModuleBoundaryTests`, `DataOwnershipTests`, Gifts unit and integration tests.

## Revisit when

- The list reaches about a thousand gifts (then `listGifts` gets paging).

## History

| Date | Change |
| --- | --- |
| 2026-11-26 | Accepted. Was backend ADR 0021. |
| 2026-12-01 | Rewritten in the full ADR template; renumbered. |
