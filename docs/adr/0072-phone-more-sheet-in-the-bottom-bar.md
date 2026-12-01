# ADR-0072: The phone's bottom bar ends with «Ще», a sheet with every other page

| | |
| --- | --- |
| **Status** | Accepted; supersedes the phone menu part of [ADR-0070](0070-notes-section-person-tabs-me-first.md) |
| **Date** | 2026-11-27 |
| **Decided by** | the owner |
| **Area** | web · navigation, phone |
| **Related** | [ADR-0070](0070-notes-section-person-tabs-me-first.md), [design rules](../rules/design.md) |

## Context

The bottom bar on a phone held the five main sections only. «Про нас», «Телеграм», «Стан» and «Профіль» were reachable
on a phone only through links on the home page or the profile page, so in the installed app member B could not find
«Про нас» at all. [ADR-0070](0070-notes-section-person-tabs-me-first.md) had kept the bar at five for that reason.

## Decision drivers

1. **Every page within two taps** on a phone, from anywhere.
2. **Labels stay readable at 360px** (the longest is «Подарунки»).
3. **The computer layout does not change.**

## Options considered

| Option | Effort | Meets the drivers | Main risk |
| --- | --- | --- | --- |
| **A. A sixth item «Ще» that opens a bottom sheet with the other pages** | ~2 h | 1 ✅ 2 ✅ (about 60px each) 3 ✅ | — |
| B. Put every page in the bar | ~1 h | 1 ✅ 2 ❌ (nine items) 3 ✅ | unreadable labels |
| C. A burger menu in the header | ~2 h | 1 ✅ 2 ✅ 3 ✅ | far from the thumb, easy to miss |
| D. Keep the links on the home page | none | 1 ❌ 2 ✅ 3 ✅ | pages stay hidden |

## Decision

**Option A.**

- The bar shows the five main sections and «Ще» (three dots). «Ще» is a button: it opens a bottom sheet
  (`Drawer anchor="bottom"`, rounded top corners, safe area at the bottom) with every page not in the bar, in the side
  menu's order: «Про нас», «Стан», «Телеграм», «Профіль» (`phoneMoreSections` in `app/shell/navigation/sections.ts`).
- While one of those pages is open, «Ще» is the selected item; a tap on a page opens it and closes the sheet.
- The computer keeps the side menu; «Профіль» stays in the header's member menu there.

## Consequences

- **Better:** every page is two taps away on a phone; the home page links stay as a shortcut.
- **Worse / accepted cost:** six items leave about 60px each at 360px.
- **Follow-up work:** a seventh page goes into the sheet, never into the bar.

## How it is checked

Shell navigation tests (the sheet lists every page not in the bar; «Ще» is selected on those pages).

## Revisit when

- A page in the sheet becomes daily use and should replace one in the bar.

## History

| Date | Change |
| --- | --- |
| 2026-11-27 | Accepted. Was web ADR 0019. |
| 2026-12-01 | Rewritten in the full ADR template; renumbered. |
