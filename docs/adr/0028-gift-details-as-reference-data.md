# ADR-0028: Personal details are reference data of the Gifts module, shown read-only on the home page

| | |
| --- | --- |
| **Status** | Accepted |
| **Date** | 2026-11-26 |
| **Decided by** | the owner |
| **Area** | backend · Gifts module, personal data |
| **Related** | [ADR-0024](0024-gifts-module-model.md), [ADR-0057](0057-google-sign-in-with-server-sessions.md), quality target SEC1 |

## Context

Choosing a gift needs small facts about the person: ring size, necklace and bracelet length, clothes and shoe sizes
(«нюансы / детали»). The sheet kept them in a corner. The family wants them on the home page next to the gifts summary,
but edited in one place only. They are personal data (body sizes).

## Decision drivers

1. **One source** — edited in one place, shown where gifts are chosen.
2. **Listable per person** — label and value rows, ordered.
3. **SEC1** — personal data only for the family.

## Options considered

| Option | Meets the drivers | Main risk |
| --- | --- | --- |
| **A. A small `Detail` aggregate in Gifts: recipient, label, value, position, version** | 1 ✅ 2 ✅ 3 ✅ (since sign-in) | — |
| B. A profile in the Identity module | 1 ✅ 2 ✅ 3 ✅ | Identity did not exist yet; the facts serve gifts, not sign-in |
| C. Free text in the module settings | 1 ✅ 2 ❌ 3 ✅ | cannot be listed per person |

## Decision

**Option A.**

- `Detail`, table `gifts.details`: recipient, label (≤ 100, such as «Кольцо»), value (≤ 200, such as «18,5–19,0»),
  `sort_order`, `xmin` version.
- Added, edited (`If-Match`) and deleted only through `/api/gifts/details`, used only on the «Настройки» tab.
- `GET /api/gifts/summary` includes all details by recipient and position; the home page shows them without edit
  controls.

## Consequences

- **Better:** one source for sizes, visible where gifts are chosen.
- **Worse / accepted cost:** personal data are kept until deleted and are never logged; since
  [ADR-0057](0057-google-sign-in-with-server-sessions.md) they are readable only with a family session.

## How it is checked

`AuthorizationRulesTests.Only_TheListedEndpoints_AreAnonymous` (details are not on the list); Gifts integration tests.

## Revisit when

- Details are needed outside gifts (then move them to a profile).

## History

| Date | Change |
| --- | --- |
| 2026-11-26 | Accepted. Was backend ADR 0025. |
| 2026-12-01 | Rewritten in the full ADR template; renumbered. |
