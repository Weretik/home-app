# ADR-0017: The Google Sheet is imported once through a keyed, idempotent command

| | |
| --- | --- |
| **Status** | Accepted |
| **Date** | 2026-11-26 |
| **Decided by** | the owner |
| **Area** | backend · Expenses module, data migration |
| **Related** | [ADR-0016](0016-expenses-module-model.md), [ADR-0021](0021-savings-jar-as-signed-movements.md), [ADR-0029](0029-gifts-import-as-sql-script.md), quality target SEC3 |

## Context

About 250 expenses and 20 incomes from October 2026 live in the Google Sheet. They must reach the production database
once and exactly, without a person typing them again and without putting the family's financial data into the
repository. The database password lives only in the App Service and in a GitHub secret.

## Decision drivers

1. **No family data in git.**
2. **Exactly once** — running the import again adds nothing.
3. **Tested** — the parsing of every cell is code with tests, not a one-off script.
4. **SEC3** — no lasting key that can write data.

## Options considered

| Option | Effort | Meets the drivers | Main risk |
| --- | --- | --- | --- |
| **A. An `ImportSheet` command that reads the tabs as the Sheets API returns them, with an import key per row under a unique index; a hidden endpoint enabled only while a key is set** | ~1 day | 1 ✅ 2 ✅ 3 ✅ 4 ✅ | an extra endpoint while the sheet lives |
| B. Export to CSV, commit a seed migration | ~2 h | 1 ❌ 2 ✅ 3 ⚠️ 4 ✅ | financial data in git history forever |
| C. Type the entries in on the site | ~3 h of typing | 1 ✅ 2 ⚠️ 3 ❌ 4 ✅ | typing mistakes |
| D. A SQL script written by hand | ~3 h | 1 ✅ 2 ⚠️ 3 ❌ 4 ✅ | no tests of the conversion |

## Decision

**Option A.**

- `ImportSheet` reads both tabs as rows of cell text (header first), checks every cell and stores all rows or none.
- Every row gets an import key (a hash of its values plus its position among identical rows) under a unique index; a
  repeat skips what is stored; a racing repeat ends in 409.
- `POST /api/expenses/imports/sheet`, hidden from OpenAPI, enabled only while the App Service setting
  `Expenses__Import__Key` is set, compared in constant time with the `X-Import-Key` header, rate limited.
- In practice the import runs against a local API and database; the stored rows are dumped with
  `pg_dump --data-only --inserts --on-conflict-do-nothing` and the script is run against production in DBeaver, so the
  production key stays unset. The «Копилка» tab is an optional third tab of the same endpoint.

## Consequences

- **Better:** the data never passes through git; the conversion is tested; the same command can catch up rows added
  to the sheet while both are in use.
- **Worse / accepted cost:** one more endpoint and an `Imports/` folder until the sheet is retired; then both can be
  removed in one change, and the import keys stay as a record of origin.

## How it is checked

Unit tests for cell parsing and keys; integration tests for the endpoint; `AuthorizationRulesTests` lists it with the
reason "the import key header, unset in production".

## Revisit when

- The sheet is retired: remove the endpoint.

## History

| Date | Change |
| --- | --- |
| 2026-11-26 | Accepted. Was backend ADR 0014. |
| 2026-12-01 | Rewritten in the full ADR template; renumbered. |
