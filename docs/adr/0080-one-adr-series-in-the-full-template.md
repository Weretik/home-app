# ADR-0080: One ADR series in `docs/adr/`, every record in the full template

| | |
| --- | --- |
| **Status** | Accepted; amends [ADR-0079](0079-one-documentation-folder.md) |
| **Date** | 2026-12-01 |
| **Decided by** | the owner |
| **Area** | repository · documentation |
| **Related** | [template](template.md), [index](README.md), [ADR-0015](0015-sdd-first-feature-delivery.md), [ADR-0032](0032-every-rule-checked-by-a-test.md), quality targets MOD2, MOD3 |

## Context

Decisions lived in three series (`decisions/repository`, `decisions/backend`, `decisions/web`), each numbered from 0001,
so «ADR 0015» meant three different records and the backend series even had two records numbered 0037. Most records
were a few lines: the decision without the options that were weighed, without the numbers it rests on, without how it
is checked or when to look again. 1 of 79 records said when to revisit it. The owner asked for ADRs named and written
as in ordinary projects: where the decision is, where the numbers are, which options could have been chosen.

## Decision drivers

1. **One number means one record** across the repository.
2. **Every record answers the same questions:** context with numbers, drivers tied to quality targets, options with
   cost and risk, the decision, consequences, the check, when to revisit.
3. **MOD2** — a record that breaks the template fails CI.
4. **MOD3** — any record is two steps from the docs map.

## Options considered

| Option | Effort | Meets the drivers | Main risk |
| --- | --- | --- | --- |
| **A. One series `docs/adr/NNNN-slug.md` numbered by date, every record rewritten in the full template, checked by a test** | ~1 day | 1 ✅ 2 ✅ 3 ✅ 4 ✅ | old numbers in past PRs and commits point elsewhere |
| B. Keep three series, rewrite the texts only | ~1 day | 1 ❌ 2 ✅ 3 ✅ 4 ✅ | «ADR 0015» stays ambiguous |
| C. Prefixed numbers (`BE-0015`, `WEB-0015`) | ~4 h | 1 ✅ 2 ❌ 3 ⚠️ 4 ✅ | a format nobody else uses |
| D. Keep as is | none | 1 ❌ 2 ❌ 3 ❌ 4 ✅ | — |

## Decision

**Option A.**

- Every ADR lives in `docs/adr/` as `NNNN-short-slug.md`, titled `# ADR-NNNN: <the decision as a statement>`, and is
  referred to as `ADR-NNNN` in code, workflows and documents.
- The records were renumbered 0001–0079 in the order they were decided; within one day the repository series first,
  then the backend, then the web. Each record's History names its old series and number.
- Every record follows [template.md](template.md): a header table (Status, Date, Decided by, Area, Related), Context,
  Decision drivers, Options considered (with «do nothing»), Decision, Consequences, How it is checked, Revisit when,
  History.
- [README.md](README.md) is the only index. A new record takes the next free number.
- `DocumentationIndexTests` fails when a record misses a section, its title does not carry its number, it is not in the
  index, or two records share a number.

## Consequences

- **Better:** «ADR-0057» names one record; every record shows its options, numbers and revisit conditions.
- **Worse / accepted cost:** old numbers in merged pull requests, commit messages and past audits point to the old
  series; the History line of each record maps them back.
- **Follow-up work:** none; a new decision starts from the template.

## How it is checked

`ArchitectureTests/Structure/DocumentationIndexTests` (template sections, title number, index, unique numbers).

## Revisit when

- The records pass a few hundred and need folders by area, or the template itself changes.

## History

| Date | Change |
| --- | --- |
| 2026-12-01 | Accepted. |
