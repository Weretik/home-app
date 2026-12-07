# ADR-0038: Everything people read is Ukrainian, kept in place without an i18n library

| | |
| --- | --- |
| **Status** | Accepted |
| **Date** | 2026-11-27 |
| **Decided by** | the owner |
| **Area** | backend + web · language |
| **Related** | [spec web/platform/001](../specs/web/platform/001-ukrainian-interface/README.md), [glossary](../specs/web/platform/001-ukrainian-interface/glossary.md), [ADR-0009](0009-mediator-pipeline.md), [ADR-0024](0024-notifications-module-and-telegram-webhook.md) |

## Context

The site and the bot were written with Russian texts, the language of the old sheets and bots. On 2026-11-27 the owner
asked for everything in Ukrainian: the web interface, and the texts the API writes for people (Telegram messages and
buttons, the schedule shown on the «Телеграм» page, validation and problem messages, the title of the to-do made from a
gift). Only family members use it; nobody asked for a language switch. Code, documentation and commits stay English.

## Decision drivers

1. **One language everywhere** people read, with one set of words (a glossary).
2. **No extra machinery** for a single language.
3. **No contract change** — error codes, commands and callback data stay.
4. **Dates, numbers and sorting** follow Ukrainian rules everywhere.

## Options considered

| Option | Meets the drivers | Main risk |
| --- | --- | --- |
| **A. Ukrainian text in place (API classes, web components and `labels.ts`); one `uk-UA` locale constant, enforced** | 1 ✅ 2 ✅ 3 ✅ 4 ✅ | a second language later needs extraction |
| B. `.resx` with `IStringLocalizer` in the API and an i18n library (i18next, FormatJS) in the web | 1 ✅ 2 ❌ 3 ✅ 4 ✅ | keys and catalogues to keep in sync for one language |
| C. Keep Russian | 1 ❌ 2 ✅ 3 ✅ 4 ⚠️ | — |

## Decision

**Option A.**

- **API.** Every text the API writes for people is Ukrainian, kept where it already lives (digest text builders,
  validators, error messages); FluentValidation's own messages are switched to Ukrainian in `MediatorSetup`. Error
  codes, callback data, commands and the HTTP contract do not change.
- **Web.** Texts are replaced in place, in components and `labels.ts` modules; no catalogue. Every `Intl` formatter,
  plural rule and `localeCompare` takes its locale from `src/platform/client/locale.ts` (`uk-UA`); the structure rule
  `oneLocale` fails on any other locale literal.
- The words come from one glossary.
- The family's data (categories, departments, items, notes), the seeded reference data, the sheet import and the
  shopping parser keep their Russian words: they are the family's data or read the family's Russian input.

## Consequences

- **Better:** no dependency, no keys; one deploy changes every message; old Telegram messages keep working buttons
  (same callback data); tests keep querying visible names.
- **Worse / accepted cost:** a second language would first move texts out of classes and components (grouped per
  feature, so the move is mechanical); old Russian data stays next to Ukrainian labels until the family renames it.

## How it is checked

Digest text tests with fixed input; validator tests assert Ukrainian messages; `npm run architecture:structure`
(`oneLocale`); web tests query Ukrainian labels.

## Revisit when

- A second interface language is needed.

## History

| Date | Change |
| --- | --- |
| 2026-11-27 | Accepted as two records: backend ADR 0037 (texts, a duplicate number) and web ADR 0014. |
| 2026-12-01 | Rewritten in the full ADR template; the API and web records merged into one; renumbered. |
