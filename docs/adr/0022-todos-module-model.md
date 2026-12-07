# ADR-0022: To-dos get their own Todos module; steps live inside the task, categories are data

| | |
| --- | --- |
| **Status** | Accepted |
| **Date** | 2026-11-26 |
| **Decided by** | the owner |
| **Area** | backend · Todos module |
| **Related** | [module page](../modules/todos.md), [spec todos/001](../specs/backend/todos/001-todos-module/README.md), [ADR-0019](0019-row-version-via-xmin-for-edits.md), [ADR-0007](0007-idempotency-key-for-creates.md), quality target PERF1 |

## Context

The family keeps its to-dos in the Google Sheet «✅ Список дел» («Все дела», 13 rows on 2026-11-26), fed by a Telegram
bot. It moves to the site with more than the sheet had: steps inside a task, a status that can always be changed back,
priorities, editable categories and a home page summary. Steps are ticked quickly, often from two phones.

## Decision drivers

1. **Quick ticks never conflict** — two phones ticking steps both land.
2. **Edits of the task itself never get lost** — stale edits are refused.
3. **Categories change without a release**, and deleting one keeps its tasks.
4. **PERF1** — a task opens without a second request; a page is at most 100 tasks.

## Options considered

| Option | Meets the drivers | Main risk |
| --- | --- | --- |
| **A. `TodoTask` root with `TaskStep` children; step changes retried on version races; `TodoCategory` its own aggregate** | 1 ✅ 2 ✅ 3 ✅ 4 ✅ | retry loop on step changes |
| B. Steps as a separate aggregate with their own versions | 1 ✅ 2 ✅ 3 ✅ 4 ⚠️ | the task's version does not cover its steps |
| C. Steps as JSON on the task | 1 ❌ (whole-list overwrite) 2 ✅ 3 ✅ 4 ✅ | lost ticks |
| D. Categories as an enum | 3 ❌ | every change is a deploy |

## Decision

**Option A.**

- Module `Todos`, schema `todos`; it knows nothing of other modules except the gifts events it handles
  ([ADR-0026](0026-integration-events-through-the-outbox.md)).
- `TodoTask` is the root; its checklist (`TaskStep`, at most 50) is in table `task_steps` (cascading foreign key) and
  changes only through the task. Every method sets `UpdatedAtUtc`, so the task row is written and its `xmin` moves.
- Task edits, status changes and deletes send the version in `If-Match` (409 when stale). Step changes take no version;
  two step changes sent together race on `xmin`, and the loser reads again and reapplies (`StepChanges`, up to 10
  attempts), so up to 10 simultaneous changes all land.
- `TodoCategory`: a table seeded with eight categories with fixed ids; tasks reference it `ON DELETE SET NULL`; names
  unique ignoring case (index on `lower(name)`).
- Task creates take an `Idempotency-Key`; category creates (unique name → 409) and step adds (a duplicate is visible and
  removed with one tap) do not.
- Enums are stored as text; priority is ranked only in queries. "Today" is the date in `Europe/Kyiv`.
- Title search: `LIKE` on `lower(title)` with a `pg_trgm` GIN index when the database allows the extension.
- The sheet's 13 rows were imported by an idempotent SQL script (`ON CONFLICT (import_key) DO NOTHING`), not an endpoint.

## Consequences

- **Better:** lists carry steps and notes; ticks never conflict.
- **Worse / accepted cost:** deleting a category writes its tasks (the foreign key action), so an open form may answer
  409 once. Repeating tasks and reminders are not modelled.

## How it is checked

`AggregateRootTests`; Todos integration tests for the step race (10 parallel changes) and the 409 paths;
`OpenApiDocumentTests` allow-list entries `createTodoCategory`, `addTodoTaskStep`, `updateTodoTaskStep` with reasons.

## Revisit when

- Repeating tasks or reminders are wanted; more than 10 simultaneous step changes happen in practice.

## History

| Date | Change |
| --- | --- |
| 2026-11-26 | Accepted. Was backend ADR 0030. |
| 2026-12-01 | Rewritten in the full ADR template; renumbered. |
