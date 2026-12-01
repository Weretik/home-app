# ADR-0077: Every entity has its own typed id

| | |
| --- | --- |
| **Status** | Accepted |
| **Date** | 2026-11-28 |
| **Decided by** | the owner |
| **Area** | backend · Domain, all modules |
| **Related** | [review F7](../architecture-review/fixes.md#f7-the-domain-model-rules-are-not-used), [ADR-0078](0078-value-objects-and-checked-aggregate-roots.md), quality target MOD2 |

## Context

Every entity used a bare `Guid` as its id, and every reference to another record (an expense's category, a task's
category, an item's department) was a `Guid` too. The compiler could not tell a note id from a category id, so a swapped
argument compiled and failed only at run time, as «not found» or, worse, a write to the wrong row. Finding F7 of the
[2026-11-27 architecture review](../architecture-review/2026-11-27-review-before.md) noted that the DDD rule of typed
ids, used in the owner's other backends, was not adopted here. 0 of 24 entities had one.

## Decision drivers

1. **MOD2** — a broken rule is noticed at once: a swapped id fails to compile.
2. **One rule without exceptions**, checked by a test.
3. **No schema or contract change.**
4. **Same approach as the owner's other backends.**

## Options considered

| Option | Effort | Meets the drivers | Main risk |
| --- | --- | --- | --- |
| **A. A hand-written `readonly record struct <Entity>Id(Guid Value)` for every entity; the Domain holds no `Guid`** | ~1 day, 25 small types | 1 ✅ 2 ✅ 3 ✅ 4 ✅ | one more file per entity |
| B. A source generator (Vogen, StronglyTypedId) | ~1 day | 1 ✅ 2 ✅ 3 ✅ 4 ❌ | one more package and generated code to learn |
| C. Typed ids for roots only | ~4 h | 1 ⚠️ 2 ❌ 3 ✅ 4 ⚠️ | the rule needs exceptions for children |
| D. Keep `Guid` | none | 1 ❌ 2 ❌ 3 ✅ 4 ❌ | swapped ids compile |

## Decision

**Option A**, in every module at once.

- Every entity has `public readonly record struct <Entity>Id(Guid Value)` beside it, or in the aggregate's
  `Identifiers/` folder when the folder would pass six files, with `New(now)` (a UUID v7 from the creation time),
  `IComparable<T>` and a `ToString()` that prints the bare value.
- Every reference inside a module uses the referenced type (`Expense.CategoryId` is a `CategoryId`). A task's source is
  a `TaskSourceId`: the id of a record in the module named by `SourceKind`, which the task never reads.
- The Domain holds no bare `Guid`. `Contracts`, commands, queries and HTTP records keep the plain `Guid`; the handler
  wraps it and a projection unwraps it only in the final `Select`.
- `ModuleDbContext` maps every typed id with `TypedIdConventions.AddTypedIds`; columns stay `uuid`, so there is no
  migration (`DataOwnershipTests.The_Migrations_MatchTheModel` proves it).

## Consequences

- **Better:** passing a `NoteId` where a `NoteCategoryId` is expected no longer compiles.
- **Worse / accepted cost:** a new entity needs one more small file; a query compares typed ids
  (`x.Id == new NoteId(c.Id)`), and `.Value` inside a `Where` cannot be translated to SQL, so it is a review point;
  an EF Core seed and a shadow key are written with the id type.

## How it is checked

`ArchitectureTests/DomainModel/TypedIdTests` fails when an entity uses a bare or shared id type, or a Domain type has a
`Guid` field, property, parameter or return value; the integration tests run every query against PostgreSQL.

## Revisit when

- The number of id types makes a generator cheaper to read than the hand-written files.

## History

| Date | Change |
| --- | --- |
| 2026-11-28 | Accepted (review F7, #56). Was backend ADR 0047. |
| 2026-11-29 | `TypedIdTests` moved to `DomainModel` (ADR-0078). |
| 2026-12-01 | Rewritten in the full ADR template; renumbered. |
