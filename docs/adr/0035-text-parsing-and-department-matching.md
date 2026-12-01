# ADR-0035: Text parsing and department matching are pure domain services ported from the bot, with learned keywords

| | |
| --- | --- |
| **Status** | Accepted |
| **Date** | 2026-11-26 |
| **Decided by** | the owner |
| **Area** | backend · Shopping module |
| **Related** | [ADR-0034](0034-shopping-module-model.md), [module page](../modules/shopping.md), quality target PERF1 |

## Context

The bot read «молоко, хлеб, яйца 10, сыр 300 г» with two regular expressions (`parseItems_`) and put every item into a
department with a keyword dictionary (`deptOf_`): exact name first, then the longest keyword whose words start words of
the name, «Другое» otherwise. When someone moved an item to another department, the bot appended «exact name →
department» to the dictionary. The family is used to these results; the site must give the same ones.

## Decision drivers

1. **Same results as the bot** for the same dictionary.
2. **Predictable and fast** — every quick add and the preview while typing (PERF1).
3. **Learns from corrections**, and a wrong lesson is easy to fix.
4. **COST1** — no paid service.

## Options considered

| Option | Cost per month | Meets the drivers | Main risk |
| --- | --- | --- | --- |
| **A. Pure domain classes ported line by line from the bot, tested with its cases; learned keywords stored** | 0 ₴ | 1 ✅ 2 ✅ 3 ✅ 4 ✅ | no typo tolerance |
| B. A language model classifies each item | a few cents a month, plus latency 0.5–2 s | 1 ❌ 2 ❌ 3 ⚠️ 4 ⚠️ | unpredictable results, needs a key |
| C. Fuzzy matching (trigram similarity in PostgreSQL) | 0 ₴ | 1 ❌ 2 ✅ 3 ⚠️ 4 ✅ | different results from the bot; `pg_trgm` refused on the server |

## Decision

**Option A.**

- `ItemTextParser`, `NameNormalizer` and `DepartmentMatcher` are pure classes in `Shopping.Domain`, ported from the bot
  with its `UNITS` list and quirks (a decimal comma splits the text, only ASCII digits are numbers).
- The matcher takes keywords in a defined order (department store order, then keyword) so ties are deterministic;
  `Application` builds it from the tables per request (a few hundred rows).
- Keywords are stored normalised and unique. Moving an item to a non-fallback department upserts its normalised name as
  a `Learned` keyword in the same save; the settings page shows «выучено» and lets the family edit or delete it.
- `GET /api/shopping/departments/match` exposes the same matcher for the preview while typing.

## Consequences

- **Better:** results equal the bot's; fully unit-tested; no service to pay or wait for.
- **Worse / accepted cost:** no stems or typo tolerance; better matching (stems, a model) would replace the matcher
  behind the same calls with its own ADR.

## How it is checked

Unit tests with the bot's cases for the parser, normaliser and matcher.

## Revisit when

- Wrong departments become a regular annoyance, or an AI feature is added to the site anyway (then compare a model on
  the same test cases first).

## History

| Date | Change |
| --- | --- |
| 2026-11-26 | Accepted. Was backend ADR 0032. |
| 2026-12-01 | Rewritten in the full ADR template; renumbered. |
