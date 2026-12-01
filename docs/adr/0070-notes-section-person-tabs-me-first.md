# ADR-0070: «Про нас» is a section of its own with person tabs, «про мене» first

| | |
| --- | --- |
| **Status** | Accepted; the phone menu part is superseded by [ADR-0072](0072-phone-more-sheet-in-the-bottom-bar.md) |
| **Date** | 2026-11-27 |
| **Decided by** | the owner |
| **Area** | web · Notes section |
| **Related** | [spec web/notes/001](../specs/web/notes/001-notes-section/README.md), [ADR-0060](0060-notes-module-model.md), [ADR-0045](0045-section-pages-as-tabs-with-state-in-the-url.md), [ADR-0069](0069-pages-start-on-the-signed-in-person.md) |

## Context

The owner asked for notes about each other as a separate page and backend module, where each member can look at notes
about themselves, about the partner, or everything. The site knows which member is signed in. The phone's bottom bar
holds five sections.

## Decision drivers

1. **Me, partner, everyone** in one tap each.
2. **The same link works for both** members.
3. **Adding a note is one line.**
4. **The bottom bar stays at five.**

## Options considered

| Option | Meets the drivers | Main risk |
| --- | --- | --- |
| **A. Tabs relative to the signed-in member («Про мене», «Про <партнера>», «Усі») in the URL; cards grouped by category; quick add on top** | 1 ✅ 2 ✅ (`?about=me`) 3 ✅ 4 ✅ | — |
| B. Tabs by fixed person names | 1 ✅ 2 ❌ 3 ✅ 4 ✅ | each member starts on the wrong tab half the time |
| C. One list with a person filter only | 1 ⚠️ 2 ✅ 3 ✅ 4 ✅ | an extra tap to see «me» |

## Decision

**Option A.**

- Feature `src/features/notes`, section `/notes` «Про нас»; on a phone it is reached from «Ще»
  ([ADR-0072](0072-phone-more-sheet-in-the-bottom-bar.md)).
- Tabs in the URL are relative to the signed-in member: «Про мене» (default), «Про <партнера>» by name, «Усі». A member
  without a person sees the two names and «Усі».
- Cards grouped by category, one statement each, with a coloured kind mark; filters (kind, category, words) live in the
  URL and stay across tabs. Quick add creates a note about the tab's person; the dialog edits everything.

## Consequences

- **Better:** the same link shows each member their own notes; adding takes one line.
- **Worse / accepted cost:** relative tabs need the signed-in person; a guest sees fixed names.

## How it is checked

Notes feature tests (relative tabs, quick add, 409 reload).

## Revisit when

- Private notes or a third person are wanted.

## History

| Date | Change |
| --- | --- |
| 2026-11-27 | Accepted. Was web ADR 0017. |
| 2026-11-27 | Phone menu part superseded by ADR-0072. |
| 2026-12-01 | Rewritten in the full ADR template; renumbered. |
