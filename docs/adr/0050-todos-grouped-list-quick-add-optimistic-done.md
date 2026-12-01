# ADR-0050: To-dos are a list grouped by day, with quick add, an optimistic done tick and steps saved at once

| | |
| --- | --- |
| **Status** | Accepted (amended the same day: a heading per day and a date filter) |
| **Date** | 2026-11-26 |
| **Decided by** | the owner |
| **Area** | web · Todos section |
| **Related** | [ADR-0033](0033-todos-module-model.md), [ADR-0045](0045-section-pages-as-tabs-with-state-in-the-url.md), [ADR-0046](0046-editing-in-dialogs-with-idempotency-and-versions.md), [ADR-0047](0047-home-page-as-a-registry-of-section-summaries.md), quality targets OFF1, PERF1 |

## Context

The «Справи» section replaces the to-do tabs of the old sheet and its bot. Tasks are short, added and ticked many times
a day from a phone, often on a weak connection. A task has optional steps and notes; on the backend every change moves
the task's version, but step writes need no `If-Match`, so quick ticks never conflict
([ADR-0033](0033-todos-module-model.md)). Unlike Expenses, a task list has no month; it is read by due date.

## Decision drivers

1. **One tap to add or tick** — no dialog for the common case.
2. **Instant feedback on a slow network** (OFF1).
3. **No doubles** from a lost answer.
4. **See which day a task is due.**

## Options considered

| Option | Meets the drivers | Main risk |
| --- | --- | --- |
| **A. List grouped by due day, a quick-add field on top, an optimistic done tick with «Скасувати», steps saved at once in the dialog** | 1 ✅ 2 ✅ 3 ✅ 4 ✅ | rollback on a failed tick |
| B. The Expenses pattern: every add and tick through a dialog | 1 ❌ 2 ⚠️ 3 ✅ 4 ✅ | too slow for many small tasks |
| C. A flat list sorted by priority | 1 ✅ 2 ✅ 3 ✅ 4 ❌ | the due day is hidden |

## Decision

**Option A.**

- `/todos` shows active tasks with a heading per day: «Прострочено», «Сьогодні», «Завтра», one heading per later due
  day, «Без терміну» last; inside a group the API's order (priority, date, creation). "Today" is the date in
  `Europe/Kyiv`. `/todos/archive` lists done and cancelled tasks grouped by completion day, with «Повернути».
  `/todos/settings` (the gear) holds the categories.
- Filters `?who=&category=&q=` and a date filter `?when=&from=&to=` live in the URL; the search writes the URL 300 ms
  after typing stops. Each member's view also shows shared tasks.
- Quick add: Enter adds a task for the chosen person, normal priority, no date, with an `Idempotency-Key` renewed after
  each success (the same title added twice on purpose is two tasks).
- The done tick is optimistic: the row leaves every cached list at once, a «Готово · Скасувати» snackbar shows; a
  failure puts rows back and says why. «Скасувати» waits for the tick, reads the task again and restores the status.
- The task dialog edits every field; steps of an existing task save at once and the dialog follows the task's query, so
  «Зберегти» uses the new version. A 409 reloads the task into the form.
- The home page gets the to-dos summary: counts per person, done in the last week, «На сьогодні» focus list.

## Consequences

- **Better:** adding and ticking take one tap; a lost answer never creates a second task.
- **Worse / accepted cost:** a short rollback when a tick fails; the feature keeps its own small list states and snackbar
  because features never import each other.

## How it is checked

Todos feature tests (grouping by Kyiv day, optimistic tick and rollback, quick-add key renewal).

## Revisit when

- Tasks get reminders or repeats ([ADR-0033](0033-todos-module-model.md)).

## History

| Date | Change |
| --- | --- |
| 2026-11-26 | Accepted with coarse groups (Скоро, Пізніше). Was web ADR 0011. |
| 2026-11-26 | Amended: a heading per day and a date filter in both lists. |
| 2026-12-01 | Rewritten in the full ADR template; renumbered. |
