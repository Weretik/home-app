# ADR-0044: The «Синій плащ» theme with light, dark and system modes, in a Berry-style dashboard frame

| | |
| --- | --- |
| **Status** | Accepted |
| **Date** | 2026-11-26 |
| **Decided by** | the owner |
| **Area** | web · UI, design |
| **Related** | [design rules](../rules/design.md), [ADR-0041](0041-react-spa-mui-react-query.md), [ADR-0072](0072-phone-more-sheet-in-the-bottom-bar.md) |

## Context

The site replaces sheets and bots for a family and is used on phones and on a computer. Before any feature it needs one
look, one colour system and one frame with navigation, so expenses, shopping, to-dos and gifts look alike. The owner
compared three palettes and four MUI dashboard templates (the official MUI dashboard, Minimal, Berry, Mantis).

## Decision drivers

1. **One look for every section** — features use tokens, never their own colours.
2. **Light and dark**, following the phone by default.
3. **Phone first** — a bottom bar on the phone, a side menu on the computer.
4. **No paid template code** — our own components in a chosen style.

## Options considered

| Option | Cost | Meets the drivers | Main risk |
| --- | --- | --- | --- |
| **A. Own «Синій плащ» palette, MUI CSS-variable colour schemes, a frame in the style of Berry, written by us** | 0 | 1 ✅ 2 ✅ 3 ✅ 4 ✅ | more own code |
| B. Buy and copy a template (Minimal, Berry Pro) | $59–69 | 1 ✅ 2 ✅ 3 ✅ 4 ❌ | licence, large unused code |
| C. The free official MUI dashboard as is | 0 | 1 ✅ 2 ✅ 3 ⚠️ 4 ✅ | no phone bottom bar, plain look |
| D. MUI default theme | 0 | 1 ⚠️ 2 ⚠️ 3 ❌ 4 ✅ | no identity, no frame |

## Decision

**Option A.**

- Palette «Синій плащ»: royal blue primary, crimson secondary, steel and silver neutrals (inspired by the mood of a game
  character, colours only). Headings in Exo 2, text in Inter, self-hosted through `@fontsource`.
- Light and dark schemes through MUI CSS variables (`colorSchemes`, `data-color-scheme` on `<html>`); the person chooses
  light, dark or system; the default is the system.
- The frame follows the Berry style: full-width header, a side menu that collapses to icons on a computer, a bottom bar
  with five sections on a phone, pages on a rounded tinted panel, gradient highlight cards on the home page. Own code.
- The rules every feature follows are in [design.md](../rules/design.md).

## Consequences

- **Better:** a palette change happens in one file; every screen looks alike.
- **Worse / accepted cost:** every screen is checked in both schemes and at phone width; the bottom bar holds at most
  five sections (more go to «Ще», [ADR-0072](0072-phone-more-sheet-in-the-bottom-bar.md)); two font packages and
  `@mui/icons-material` in the bundle (icons imported one by one).

## How it is checked

Theme tokens only (no colour literals outside `src/app/theme`, checked by `npm run architecture:structure`); the design
checklist in each web spec audit.

## Revisit when

- The family finds a scheme hard to read outdoors, or the bundle grows past the PERF2 budget.

## History

| Date | Change |
| --- | --- |
| 2026-11-26 | Accepted. Was web ADR 0005. |
| 2026-12-01 | Rewritten in the full ADR template; renumbered. |
