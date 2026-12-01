# ADR-0051: Value objects are record structs, aggregate roots are checked

| | |
| --- | --- |
| **Status** | Accepted |
| **Date** | 2026-11-28 |
| **Decided by** | the owner |
| **Area** | backend · Domain, all modules |
| **Related** | [review F7](../architecture-review/fixes.md#f7-the-domain-model-rules-are-not-used), [ADR-0050](0050-typed-ids-for-every-entity.md), [ADR-0018](0018-migrations-as-bundles-in-deploy.md), quality target MOD2 |

## Context

[ADR-0050](0050-typed-ids-for-every-entity.md) closed the typed-id part of finding F7 of the
[2026-11-27 architecture review](../architecture-review/2026-11-27-review-before.md). Two DDD checklist rules were still
open:

- **Value objects.** Small values without an identity (`AmountStep`, `VariantDraft`, `MemberProfile`, `ParsedItem`,
  `KeywordRule`, `DueSlot`, `DigestWindow`) were `sealed record` classes, and a limit's amount history was a class with
  hand-written equality. Nothing checked a new one.
- **Aggregate roots.** The roots carried `IAggregateRoot` and the parts did not, but no test checked it. The gap was
  real: `SchedulerHeartbeat` had an `int` key, was not an `Entity<TId>` and had no mark. `AmountStep` was also returned
  over HTTP as a Domain type.

## Decision drivers

1. **MOD2** — a broken domain rule fails CI in the same pull request.
2. **One rule without exceptions.**
3. **The previous release keeps working during a deploy** (add first, remove later).

## Options considered

| Option | Effort | Meets the drivers | Main risk |
| --- | --- | --- | --- |
| **A. Value objects as `readonly record struct`; roots marked and tested; the heartbeat moves to a new table with a typed id** | ~1 day | 1 ✅ 2 ✅ 3 ✅ | two migrations for the heartbeat |
| B. Change the heartbeat key in place | ~1 day | 1 ✅ 2 ✅ 3 ❌ | the running release queries `id = 1` on a `uuid` column |
| C. Mark roots without a test | ~1 h | 1 ❌ 2 ⚠️ 3 ✅ | the heartbeat shows unchecked rules drift |
| D. Keep record classes | none | 1 ❌ 2 ❌ 3 ✅ | nullable values compared by reference first |

## Decision

**Option A.**

- A value object is a `readonly record struct`. A value that holds a collection (`AmountHistory`) has its own `Equals`
  and `GetHashCode` over the items, and its `default` is a valid value.
- The Domain holds no record classes and no class with value equality.
- Every stored Domain type is an `Entity<TId>` with a typed id; roots are marked `IAggregateRoot`, only roots get a
  `DbSet`, and every other entity is held by its root.
- `SchedulerHeartbeat` becomes a root with `SchedulerHeartbeatId` in a new table `notifications.scheduler_heartbeats`
  that starts with the last tick of the old one; the old `scheduler_heartbeat` stays for the previous release and a
  later migration drops it ([ADR-0018](0018-migrations-as-bundles-in-deploy.md)).
- HTTP responses carry Application read records: `GetBudget` returns `AmountStepItem` (the web keeps an `AmountStep`
  alias).

## Consequences

- **Better:** a new value type, entity or `DbSet` that breaks the rules fails the architecture tests.
- **Worse / accepted cost:** a nullable value object is `Nullable<T>` and is read with `is { } value`.
- **Follow-up work:** the migration `DropOldSchedulerHeartbeat` after this change is deployed (done in #59).

## How it is checked

`ArchitectureTests/DomainModel/ValueObjectTests`, `AggregateRootTests`, `TypedIdTests` and `DomainEncapsulationTests`.

## Revisit when

- A value object needs to be large or mutable enough that a struct copy costs more than it saves.

## History

| Date | Change |
| --- | --- |
| 2026-11-28 | Accepted (review F7, #58). Was backend ADR 0048. |
| 2026-11-29 | The old heartbeat table dropped (#59). |
| 2026-12-01 | Rewritten in the full ADR template; renumbered. |
