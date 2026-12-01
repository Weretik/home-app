# ADR-0060: Notes about each other get their own Notes module; one note is one statement

| | |
| --- | --- |
| **Status** | Accepted |
| **Date** | 2026-11-27 |
| **Decided by** | the owner |
| **Area** | backend · Notes module |
| **Related** | [spec notes/001](../specs/backend/notes/001-notes-module/README.md), [module page](../modules/notes.md), [ADR-0061](0061-current-member-through-identity-contracts.md), [ADR-0033](0033-todos-module-model.md), quality target PERF1 |

## Context

The owner asked for a place where the family members keep what each of them likes, dislikes or should know about the
other («likes these flowers, not the milk from that shop, but the one from this one»), editable by either of them about
either of them, and asked explicitly for its own backend module, schema and section, not part of the profile. Volume:
hundreds of notes and about ten categories.

## Decision drivers

1. **Its own module** — the owner's explicit ask; independent change.
2. **Reads like a sentence** — one note, one statement.
3. **Who wrote what** is visible, set by the server.
4. **PERF1** — the list in one request.

## Options considered

| Option | Meets the drivers | Main risk |
| --- | --- | --- |
| **A. Module `Notes`: `Note` about one person with a kind (`Likes`, `Dislikes`, `Fact`), title, description, place, «important», category** | 1 ✅ 2 ✅ 3 ✅ 4 ✅ | — |
| B. Part of the Identity profile | 1 ❌ 2 ✅ 3 ✅ 4 ✅ | mixes sign-in with family content |
| C. One note per thing with both a like and a dislike place | 1 ✅ 2 ❌ 3 ✅ 4 ✅ | one note says two things |

## Decision

**Option A.**

- Module `Notes`, schema `notes`; it knows only `Identity.Contracts` (who is signed in).
- `Note` is about one person; a like and a dislike of the same thing in different shops are two notes.
- Nothing is private: both members read and change every note. Author and last editor are the signed-in member, set by
  the server.
- `NoteCategory` is editable data seeded with ten categories, foreign key `ON DELETE SET NULL`, names unique ignoring
  case.
- Creates take an `Idempotency-Key`; edits and deletes take the `xmin` version in `If-Match`; category creates rely on
  the unique name.
- The list is one query without paging (at most 1000 rows), filtered by person, kind, category and words; the search is
  a case-insensitive `LIKE` on title, description and place without an index (the hosting forbids `pg_trgm`).

## Consequences

- **Better:** the web switches «про мене», «про партнера» and «усі» with one cheap request each.
- **Worse / accepted cost:** a sequential scan for search (fine at hundreds of rows); a third allowlisted account can
  read and write notes without an author. Photos, links to gifts and a home summary are not modelled.

## How it is checked

`ModuleBoundaryTests`; Notes unit and integration tests; `A_PagedList_ServesAtMost100RowsAPage` lists this unpaged list
as an exception with its reason.

## Revisit when

- Notes pass about 1 000 (then paging and an index); private notes are wanted.

## History

| Date | Change |
| --- | --- |
| 2026-11-27 | Accepted. Was backend ADR 0039. |
| 2026-12-01 | Rewritten in the full ADR template; renumbered. |
