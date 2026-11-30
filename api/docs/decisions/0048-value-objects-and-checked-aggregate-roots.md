# 0048. Value objects are record structs, aggregate roots are checked

Status: accepted, 2026-11-28.

## Context

[ADR 0047](0047-typed-ids-for-every-entity.md) closed the typed-id part of finding F7 of the
[2026-11-27 architecture review](../../../docs/reviews/2026-11-27-architecture-before.md). The other two DDD
checklist rules were still open:

- **Value objects.** Small values without an identity of their own (`AmountStep`, `VariantDraft`, `MemberProfile`,
  `ParsedItem`, `KeywordRule`, `DueSlot`, `DigestWindow`) were `sealed record` classes, and the amount history of a
  limit was a class with hand-written equality. Nothing checked a new one.
- **Aggregate roots.** The roots carried `IAggregateRoot` and the parts (`TaskStep`, `GiftVariant`) did not, but no
  test checked it. The gap was real: `SchedulerHeartbeat` was stored with an `int` key, was not an `Entity<TId>` and
  had no mark, so the typed-id tests did not see it. `AmountStep` was also returned over HTTP as a Domain type.

The owner decided on 2026-11-28 to finish F7.

## Decision

- A value object is a `readonly record struct`: immutable, equal by its fields, never null. A value that holds a
  collection (`AmountHistory`) is a `readonly record struct` with its own `Equals` and `GetHashCode` over the items,
  and its `default` means a valid value (an amount history of 0), never a broken one.
- The Domain holds no record classes and no class with value equality (`IEquatable<Self>`).
- Every stored Domain type is an `Entity<TId>` with a typed id. Aggregate roots are marked with `IAggregateRoot`, only
  roots get a `DbSet`, and every other entity is held by its root (a field or collection of the root).
- `SchedulerHeartbeat` becomes a root with a typed id, `SchedulerHeartbeatId`. Its rows move to a new table,
  `notifications.scheduler_heartbeats` (`uuid` key), that starts with the last tick of the old one; the old
  `scheduler_heartbeat` stays for the previous release during the deploy (add first, remove later) and a later
  migration drops it.
- HTTP responses carry Application read records, not Domain values: `GetBudget` returns `AmountStepItem` (the OpenAPI
  schema `AmountStep` is renamed `AmountStepItem`; the web keeps its `AmountStep` alias).
- `ArchitectureTests/DomainModel/ValueObjectTests` and `AggregateRootTests` enforce this, next to the moved
  `TypedIdTests` and `DomainEncapsulationTests`.

## Options considered

- **Keep record classes** (no work): they are immutable too, but can be null and are compared through a reference
  first; the checklist rule stays open. Rejected.
- **Mark roots without a test**: the marks were already right, but `SchedulerHeartbeat` shows that an unchecked rule
  drifts. Rejected.
- **Change the heartbeat key in place** (one migration): the previous release, still running while the migration
  runs, would query `id = 1` against a `uuid` column and fail. Rejected for the add-first rule.

## Consequences

- A nullable value object is `Nullable<T>`: code reads it with `is { } value` instead of a null check on a reference.
- A new value type, entity or `DbSet` that breaks the rules fails the architecture tests.
- The follow-up migration `DropOldSchedulerHeartbeat` drops `notifications.scheduler_heartbeat` after this change is
  deployed.
