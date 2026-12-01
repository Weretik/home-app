# ADR-0029: The gifts sheet is imported once by a hand-run SQL script, with no import code in the module

| | |
| --- | --- |
| **Status** | Accepted |
| **Date** | 2026-11-26 |
| **Decided by** | the owner |
| **Area** | backend · Gifts module, data migration |
| **Related** | [ADR-0017](0017-one-time-sheet-import.md), [ADR-0024](0024-gifts-module-model.md), [ADR-0027](0027-gift-categories-as-editable-data.md) |

## Context

The «🎁 Список подарков» sheet holds 91 gifts, their links, variants hidden in the notes, and the details. They must
reach production once, when the module goes live, and the sheet then stops being used. For Expenses the import was a
keyed endpoint ([ADR-0017](0017-one-time-sheet-import.md)) because that sheet kept growing for a while; even there the
rows reached production as a SQL dump.

## Decision drivers

1. **Once and exactly** — a second run changes nothing.
2. **No lasting code or key** for a one-time move.
3. **No family data in git.**

## Options considered

| Option | Effort | Meets the drivers | Main risk |
| --- | --- | --- | --- |
| **A. A SQL script made outside the repository, `ON CONFLICT DO NOTHING`, run by hand in DBeaver** | ~2 h | 1 ✅ 2 ✅ 3 ✅ | conversion not covered by tests |
| B. A keyed import endpoint like Expenses | ~1 day | 1 ✅ 2 ❌ 3 ✅ | code and a key for a single run |
| C. Type the 91 gifts in on the site | ~3 h | 1 ⚠️ 2 ✅ 3 ✅ | typing mistakes, variants lost |

## Decision

**Option A.**

- No import endpoint, key or code in the Gifts module.
- The sheet is converted once into a SQL script outside the repository: inserts into `gifts.gifts`,
  `gifts.gift_variants` and `gifts.details` with fixed ids and the seeded category ids, each with `ON CONFLICT DO NOTHING`.
- Lines of «Другие варианты» in the notes become `gift_variants` rows in order; the rest stays in `notes`. Rows marked
  «Куплено» become `Gifted`.
- The script runs locally first (counts compared with the sheet), then against production after the deploy that applies
  the module's `Initial` migration.
- The module depends on the import only through fixed table and column names.

## Consequences

- **Better:** nothing to maintain after the move; no secret to set and remove.
- **Worse / accepted cost:** the conversion is checked by comparing counts, not by tests; a schema change of these
  tables before the import must keep the script working. Gifts added on the site before the import cannot collide (the
  app uses UUID v7 ids).

## How it is checked

Row counts compared with the sheet locally and in production after the run.

## Revisit when

- Not applicable after the import; a future import of other data chooses again between A and B by how often it runs.

## History

| Date | Change |
| --- | --- |
| 2026-11-26 | Accepted. Was backend ADR 0026. |
| 2026-12-01 | Rewritten in the full ADR template; renumbered. |
