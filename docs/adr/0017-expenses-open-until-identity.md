# ADR-0017: Expenses stay readable and editable without sign-in until the Identity module exists

| | |
| --- | --- |
| **Status** | Superseded by [ADR-0037](0037-google-sign-in-with-server-sessions.md) on 2026-11-27 |
| **Date** | 2026-11-26 |
| **Decided by** | the owner |
| **Area** | backend · security (temporary) |
| **Related** | [ADR-0011](0011-rate-limits-on-anonymous-writes.md), [ADR-0007](0007-idempotency-key-for-creates.md), [ADR-0019](0019-row-version-via-xmin-for-edits.md), quality target SEC1 |

## Context

The site had no authentication yet; backend number 0009 was reserved for it and still open. The Expenses module held
the family's real incomes, expenses and savings. The owner decided to build the module and import the data first and
to add sign-in as a separate feature next. To stop using the sheet the family needed to add and correct entries on the
site at once.

## Decision drivers

1. **Stop using the sheet now** — entries are added on the site from day one.
2. **SEC1** — nobody outside the family reads or changes data (the target this decision knowingly breaks for a short
   time).
3. **Limit the damage** while the risk is open.

## Options considered

| Option | Time to the family using the site | Meets the drivers | Main risk |
| --- | --- | --- | --- |
| **A. Open reads and writes for about a day, with mitigations, sign-in next** | now | 1 ✅ 2 ❌ (accepted, temporary) 3 ✅ | anyone who finds the address can change data |
| B. Reads open, writes closed until sign-in | now for reading | 1 ❌ 2 ⚠️ 3 ✅ | the sheet stays in use |
| C. Wait for sign-in before going live | +1 day | 1 ❌ 2 ✅ 3 ✅ | one more day on the sheet |
| D. A shared password in the web app | +2 h | 1 ✅ 2 ❌ (the password ends up in the build) 3 ⚠️ | false sense of safety |

## Decision

**Option A**, as a temporary record.

- All Expenses endpoints anonymous: reads and creating, editing and deleting expenses, incomes and savings movements.
- Mitigation: every write uses the `PublicWrite` rate limit (60 a minute per address,
  [ADR-0011](0011-rate-limits-on-anonymous-writes.md)); the API runs on a long App Service host name published
  nowhere; CORS admits only the web app; the site is not indexed; creates are idempotent and edits version-checked;
  the imported history can be loaded again from the import scripts.
- The keyed import stays closed; its key is unset in production.
- The sign-in feature must close every Expenses endpoint in the same change that introduces it.

## Consequences

- **Accepted risk:** for about a day anyone who found the API address could read, change or delete records at the rate
  limit's pace.
- **Resolved:** [ADR-0037](0037-google-sign-in-with-server-sessions.md) closed every endpoint by default on
  2026-11-27.

## How it is checked

Replaced by `AuthorizationRulesTests.Only_TheListedEndpoints_AreAnonymous` since ADR-0037.

## Revisit when

- Not applicable: superseded.

## History

| Date | Change |
| --- | --- |
| 2026-11-26 | Accepted with writes closed, then amended the same day to open writes. Was backend ADR 0015. |
| 2026-11-27 | Superseded by ADR-0037 (Google sign-in, closed by default). |
| 2026-12-01 | Rewritten in the full ADR template; renumbered. |
