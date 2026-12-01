# ADR-0045: A section's pages are tabs, and the month and filters live in the URL

| | |
| --- | --- |
| **Status** | Accepted |
| **Date** | 2026-11-26 |
| **Decided by** | the owner |
| **Area** | web · navigation, state |
| **Related** | [ADR-0041](0041-react-spa-mui-react-query.md), [ADR-0047](0047-home-page-as-a-registry-of-section-summaries.md), [ADR-0052](0052-deep-link-opens-a-record.md), [rules/web.md](../rules/web.md) |

## Context

The Expenses section replaces a sheet with many tabs (Расходы, Доходы, Обзор, Лимиты, План, Платежи, По месяцам,
Копилка, Категорії). Every tab shows one month, and the family members send each other links to «that month, only
groceries». The bottom bar holds at most five sections, so the tabs cannot become sections of their own.

## Decision drivers

1. **A link, a reload or «Назад» shows the same month and filters.**
2. **No dead tabs** — a page appears when it is built.
3. **No state library** for page state.

## Options considered

| Option | Meets the drivers | Main risk |
| --- | --- | --- |
| **A. Tabs as links to nested routes; month and filters in URL search params; server data in TanStack Query keyed by them** | 1 ✅ 2 ✅ 3 ✅ | invalid params must be handled |
| B. Tabs as local component state; month in a global store (Zustand/Context) | 1 ❌ 2 ✅ 3 ❌ | links and reloads lose the view |
| C. Each tab a separate section in the menu | 1 ✅ 2 ✅ 3 ✅ | breaks the five-section bottom bar |

## Decision

**Option A.**

- A section with several pages shows them as tabs under its title; tabs link to nested routes (`/expenses`,
  `/expenses/incomes`); the list of pages is one file per feature (for example `expenses-pages.ts`).
- The month and list filters live in search params (`?year=2026&month=10&payer=Shared`); without them a page shows the
  current month and no filter. Switching tabs keeps the month and drops the filters.
- Server data stays in TanStack Query; URL params are part of its query keys. Hooks `use-month-param.ts` and
  `use-filter-param.ts` read and write them.

## Consequences

- **Better:** links and the back button work; adding a page is one entry plus one route.
- **Worse / accepted cost:** invalid params fall back to the current month or no filter instead of an error.

## How it is checked

Tests of the param hooks and of the section tabs (`SectionTabs`); the pattern is reused by every section since.

## Revisit when

- A page needs state too large or private for a URL (then keep it in session storage, not a global store).

## History

| Date | Change |
| --- | --- |
| 2026-11-26 | Accepted. Was web ADR 0006. |
| 2026-12-01 | Rewritten in the full ADR template; renumbered. |
