# ADR-0047: The home page shows one section summary at a time, picked from a registry

| | |
| --- | --- |
| **Status** | Accepted |
| **Date** | 2026-11-26 |
| **Decided by** | the owner |
| **Area** | web · home page |
| **Related** | [ADR-0023](0023-month-summary-computed-on-read.md), [ADR-0043](0043-feature-folders-checked-in-ci.md), [ADR-0045](0045-section-pages-as-tabs-with-state-in-the-url.md), quality target PERF1 |

## Context

The old sheet had a «Сводка» tab: incomes, expenses, result, savings jar, limits, who spent what and top categories. The
Expenses pages are lists without totals, and the owners asked for that summary on the home page, with a switcher that
later also shows to-dos and every other section. Features never import each other
([ADR-0043](0043-feature-folders-checked-in-ci.md)).

## Decision drivers

1. **One request** for the home page, not one per section (PERF1 on a cold phone).
2. **Adding a summary is one line** in one place.
3. **Feature isolation** stays intact.
4. **Links keep the summary and month.**

## Options considered

| Option | Meets the drivers | Main risk |
| --- | --- | --- |
| **A. A switcher over a registry `summary-sections.ts`; each summary is a folder in `features/home` with its own `*-api.ts`; the open one in `?s=`** | 1 ✅ 2 ✅ 3 ✅ 4 ✅ | small label maps duplicated |
| B. All summaries stacked on one page | 1 ❌ 2 ✅ 3 ✅ 4 ⚠️ | 6 requests per open |
| C. Each section exports its summary component | 1 ✅ 2 ✅ 3 ❌ 4 ✅ | features import each other |
| D. One backend endpoint for the whole dashboard | 1 ✅ 2 ⚠️ 3 ✅ 4 ✅ | a module that reads every module |

## Decision

**Option A.**

- `/` shows one section's summary, picked with a `ToggleButtonGroup` under the title; the open one is `?s=expenses`;
  a missing or unknown key opens the first built summary.
- The registry `features/home/page/summary-sections.ts` holds key, label, icon and component (or `null`, shown
  disabled «скоро»).
- A summary lives in the home feature and reads its data through its own `*-api.ts`; the few labels and formatters it
  needs are duplicated rather than imported.
- A month summary uses the same `?year=&month=` params as the section pages.
- The Expenses summary reproduces «Сводка» without «План / Факт / Прогноз» (added later as the forecast).

## Consequences

- **Better:** one request per home page; a link opens the same summary and month.
- **Worse / accepted cost:** small label maps exist twice, covered by both features' tests; the old «Скоро» cards are
  gone, the home page links only to service pages for phones.

## How it is checked

`npm run architecture:structure` (no feature imports another); home summary tests.

## Revisit when

- The family wants several summaries visible at once (then a backend dashboard endpoint, option D).

## History

| Date | Change |
| --- | --- |
| 2026-11-26 | Accepted. Was web ADR 0008. |
| 2026-12-01 | Rewritten in the full ADR template; renumbered. |
