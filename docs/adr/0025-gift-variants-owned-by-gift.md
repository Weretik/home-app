# ADR-0025: Gift variants are part of the gift and are replaced as a whole on each edit

| | |
| --- | --- |
| **Status** | Accepted |
| **Date** | 2026-11-26 |
| **Decided by** | the owner |
| **Area** | backend · Gifts module, data |
| **Related** | [ADR-0024](0024-gifts-module-model.md), [ADR-0020](0020-row-version-via-xmin-for-edits.md), [ADR-0078](0078-value-objects-and-checked-aggregate-roots.md) |

## Context

One gift often has several candidates: other shops or models, each with a link and sometimes a price. In the sheet they
were lines like «Другие варианты: …» inside the notes, hard to read and impossible to open from a phone. The family
wants to add and remove them easily. A gift has at most a handful of variants.

## Decision drivers

1. **One edit, one request** — the gift dialog saves everything at once.
2. **No interleaved edits** — two people editing variants cannot mix their changes.
3. **Queryable** — the import and later queries read variants without parsing.

## Options considered

| Option | Meets the drivers | Main risk |
| --- | --- | --- |
| **A. `GiftVariant` entity inside the `Gift` aggregate, owned collection, list replaced on update** | 1 ✅ 2 ✅ 3 ✅ | variant ids change on each edit |
| B. Variants as a separate aggregate with own endpoints | 1 ❌ 2 ❌ 3 ✅ | more requests and races |
| C. Variants as JSON in a column of `gifts` | 1 ✅ 2 ✅ 3 ❌ | the import and queries must parse JSON |

## Decision

**Option A.**

- `GiftVariant`: optional title (≤ 200), link (required, absolute `http`/`https`, ≤ 2000), optional price, position;
  at most 20 per gift.
- Stored in `gifts.gift_variants` (`gift_id` foreign key, `ON DELETE CASCADE`), mapped as an EF Core owned collection:
  no `DbSet`, no endpoint of its own.
- Create and update send the whole ordered list; an update replaces the stored list (target values, not deltas), so a
  repeat changes nothing visible. Variant ids are new after every update.
- A change of the variants alone moves the gift's version: the `DbContext` marks the gift modified, so the `xmin` check
  covers the whole aggregate.

## Consequences

- **Better:** one request edits a gift completely; no separate variant API.
- **Worse / accepted cost:** an edit deletes and inserts up to 20 rows (negligible); variant ids are not stable, so
  "bought this variant" would first need a stable key.

## How it is checked

`AggregateRootTests.Every_Part_IsHeldByItsRoot` and `Only_AggregateRoots_HaveADbSet`; Gifts integration tests for the
version moving on a variant-only change.

## Revisit when

- Something must refer to one variant over time (then give variants a stable key).

## History

| Date | Change |
| --- | --- |
| 2026-11-26 | Accepted. Was backend ADR 0022. |
| 2026-12-01 | Rewritten in the full ADR template; renumbered. |
