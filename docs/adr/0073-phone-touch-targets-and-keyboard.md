# ADR-0073: Phone tap targets of 44px in the theme, rows that never squeeze, room for the keyboard

| | |
| --- | --- |
| **Status** | Accepted |
| **Date** | 2026-11-27 |
| **Decided by** | the owner |
| **Area** | web · UI, phone |
| **Related** | [spec web/platform/002](../specs/web/platform/002-mobile-ux/README.md), [design rules](../rules/design.md) |

## Context

The site is used mostly as an installed app on Android phones. A review of every page at 360 and 412px found no
sideways scroll, but:

- row «⋮» buttons of 30px, icon buttons of 36px and buttons 37px high;
- phone rows that put a comment in a 150px column next to the amount;
- spending limits squeezed to a few characters a line next to their amounts;
- two dialogs that were not full screen;
- disabled scroll arrows of the section tabs taking room;
- filters that took a third of the screen;
- Chrome on Android keeps the layout viewport when the keyboard opens, so a full-screen dialog's actions sit under it.

## Decision drivers

1. **Tap targets at least 44×44px** (WCAG 2.5.5, Apple and Material guidance) on touch screens.
2. **A computer keeps the compact look.**
3. **New screens get it for free**, without per-screen sizes.
4. **The actions stay above the keyboard.**

## Options considered

| Option | Effort | Meets the drivers | Main risk |
| --- | --- | --- | --- |
| **A. Sizes in the theme under `@media (pointer: coarse)`; row layouts that stack; `interactive-widget=resizes-content`** | ~1 day | 1 ✅ 2 ✅ 3 ✅ 4 ✅ | a touch laptop gets the touch sizes |
| B. Fix sizes screen by screen | ~1 day, again for each new screen | 1 ⚠️ 2 ✅ 3 ❌ 4 ⚠️ | the next screen forgets |
| C. Bigger sizes for everyone | ~2 h | 1 ✅ 2 ❌ 3 ✅ 4 ❌ | a bulky computer layout |

## Decision

**Option A.**

- **Tap targets in the theme** (`app/theme/phone-overrides.ts`), only under `@media (pointer: coarse)`: icon and toggle
  buttons at least 44×44px; buttons at least 40px with an invisible 44px hit area (`::after`); clickable chips and small
  icon buttons inside fields keep their look and get the same hit area; list item buttons at least 48px.
- **Tabs on a phone** have no 90px minimum width, and a disabled scroll arrow takes no room.
- **Phone rows:** the title, the amount and «⋮» share the first line; the details take the whole width under them
  (`expenses/month-view/CompactRow.tsx`). Rows with more to say stack. A name is never put in a narrow column.
- **Keyboard:** the viewport meta says `interactive-widget=resizes-content`; the bottom bar hides while a text field has
  focus (`:has()`).
- Every add or edit dialog is full screen below `sm`.

## Consequences

- **Better:** new screens get the touch sizes for free; no screen sets its own touch sizes.
- **Worse / accepted cost:** a computer with a touch screen gets the touch sizes too, which is what its user needs; a
  browser without `:has()` keeps the bar above the keyboard, which still works.

## How it is checked

Theme tests of the overrides; the design rules' checklist for every new screen at 360px.

## Revisit when

- The family starts using a tablet or a computer with a touch screen as the main device.

## History

| Date | Change |
| --- | --- |
| 2026-11-27 | Accepted. Was web ADR 0020. |
| 2026-12-01 | Rewritten in the full ADR template; renumbered. |
