# ADR-0067: The interface is Ukrainian, with strings in place and one locale constant

| | |
| --- | --- |
| **Status** | Accepted |
| **Date** | 2026-11-27 |
| **Decided by** | the owner |
| **Area** | web · language |
| **Related** | [spec web/platform/001](../specs/web/platform/001-ukrainian-interface/README.md), [glossary](../specs/web/platform/001-ukrainian-interface/glossary.md), [ADR-0058](0058-ukrainian-user-facing-texts.md) (API) |

## Context

The site was written with Russian texts, the language of the old sheets and bots. On 2026-11-27 the owner asked for the
whole interface in Ukrainian. Only family members use it; nobody asked for a language switch.

## Decision drivers

1. **One language** throughout, with one set of words (a glossary).
2. **No extra machinery** for a single language.
3. **Dates, numbers and sorting** follow Ukrainian rules everywhere.

## Options considered

| Option | Meets the drivers | Main risk |
| --- | --- | --- |
| **A. Replace texts in place (components, `labels.ts`); one locale constant `uk-UA` for every `Intl` call, enforced** | 1 ✅ 2 ✅ 3 ✅ | a second language later needs extraction |
| B. An i18n library (i18next, FormatJS) with a catalogue | 1 ✅ 2 ❌ 3 ✅ | keys to keep in sync for one language |
| C. Keep Russian | 1 ❌ | — |

## Decision

**Option A.**

- Texts are replaced in place, in components and `labels.ts` modules; no i18n library or catalogue.
- Every `Intl` formatter, plural rule and `localeCompare` takes its locale from `src/platform/client/locale.ts`
  (`uk-UA`); the structure rule `oneLocale` fails on any other locale literal.
- The family's data (categories, departments, items, notes) is not translated; API texts come in Ukrainian
  ([ADR-0058](0058-ukrainian-user-facing-texts.md)).
- The words come from one glossary.

## Consequences

- **Better:** no dependency, no keys; tests keep querying visible names.
- **Worse / accepted cost:** a second language would first move texts out of components; old Russian data stays next to
  Ukrainian labels until the family renames it.

## How it is checked

`npm run architecture:structure` (`oneLocale`); tests query Ukrainian labels.

## Revisit when

- A second language is needed.

## History

| Date | Change |
| --- | --- |
| 2026-11-27 | Accepted. Was web ADR 0014. |
| 2026-12-01 | Rewritten in the full ADR template; renumbered. |
