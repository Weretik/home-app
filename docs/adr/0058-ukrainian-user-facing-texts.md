# ADR-0058: Texts the API and the bot write for people are Ukrainian, kept in place

| | |
| --- | --- |
| **Status** | Accepted |
| **Date** | 2026-11-27 |
| **Decided by** | the owner |
| **Area** | backend · texts |
| **Related** | [ADR-0067](0067-ukrainian-interface.md) (web), [ADR-0009](0009-mediator-pipeline.md), [ADR-0036](0036-notifications-module-and-telegram-webhook.md) |

## Context

The site's interface moves to Ukrainian ([ADR-0067](0067-ukrainian-interface.md)). The API also writes texts people
read: Telegram messages and buttons, the schedule shown on the «Телеграм» page, validation and problem messages, the
title of the to-do made from a gift. There is one audience and one language.

## Decision drivers

1. **One language everywhere** people read.
2. **No contract change** — codes, commands and callback data stay.
3. **Little machinery** for one language.

## Options considered

| Option | Meets the drivers | Main risk |
| --- | --- | --- |
| **A. Ukrainian text in the class that already holds it; no resource files, no culture negotiation** | 1 ✅ 2 ✅ 3 ✅ | a second language later needs extraction |
| B. `.resx` resources with `IStringLocalizer` | 1 ✅ 2 ✅ 3 ❌ | machinery for one language |
| C. Keep Russian in the API | 1 ❌ 2 ✅ 3 ✅ | mixed languages |

## Decision

**Option A.**

- Every text the API writes for people is Ukrainian, kept where it already lives (digest text builders, validators,
  error messages); FluentValidation's own messages are switched to Ukrainian in `MediatorSetup`.
- Error codes, callback data, commands and the HTTP contract do not change.
- Seeded reference data, the sheet import and the shopping parser keep their Russian words: they are the family's data
  or read the family's Russian input.

## Consequences

- **Better:** one deploy changes every message; old Telegram messages keep working buttons (same callback data).
- **Worse / accepted cost:** a second language would need resource files; texts are grouped per feature, so the move is
  mechanical.

## How it is checked

Digest text tests with fixed input; validator tests assert Ukrainian messages.

## Revisit when

- A second interface language is needed.

## History

| Date | Change |
| --- | --- |
| 2026-11-27 | Accepted. Was backend ADR 0037 (texts), a duplicate number. |
| 2026-12-01 | Rewritten in the full ADR template; given its own number in the single series. |
