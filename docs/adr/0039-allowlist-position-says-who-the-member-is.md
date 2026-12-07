# ADR-0039: The position on the allowlist says which family member signed in

| | |
| --- | --- |
| **Status** | Accepted |
| **Date** | 2026-11-27 |
| **Decided by** | the owner |
| **Area** | backend · Identity module |
| **Related** | [spec identity/002](../specs/backend/identity/002-who-is-signed-in/README.md), [ADR-0037](0037-google-sign-in-with-server-sessions.md), [ADR-0041](0041-current-member-through-identity-contracts.md), [Web design decisions](../architecture/web.md#pages-start-on-the-signed-in-person-switching-by-hand-stays) |

## Context

After sign-in ([ADR-0037](0037-google-sign-in-with-server-sessions.md)) the web app knew the member's e-mail, name and
picture, but not which of the two named members it was. The sections still asked by hand: Shopping «Я», the to-do filter
«Кому», the gift filter «Для кого». The owner asked that every page start on whoever signed in. The modules already
name the two members in their enums (Shopping `Person`, Todos `Assignee`, Gifts `Recipient`, Notifications `Audience`).

## Decision drivers

1. **No new settings** — the owner had just set the App Service variables.
2. **No new screen or table.**
3. **A mix-up is fixed at once.**

## Options considered

| Option | Meets the drivers | Main risk |
| --- | --- | --- |
| **A. The allowlist index: entry 0 is member B, entry 1 is member A (as the deploy guide already said)** | 1 ✅ 2 ✅ 3 ✅ (swap two variables) | meaning by position |
| B. A setting per person (`Identity:Members:<member> = <e-mail>`) | 1 ❌ 2 ✅ 3 ✅ | rename the variables just set |
| C. A choice stored on first sign-in | 1 ✅ 2 ❌ 3 ⚠️ | a screen and a table for two people |

## Decision

**Option A.** `FamilyAllowlist` keeps each entry's index (an empty or missing index keeps its place) and
`PersonOf(email)` returns member B for entry 0, member A for entry 1, and null for any later entry or unknown e-mail.
The value travels as `person` (`FamilyPerson`, nullable) on `GET /api/identity/me` and on the sign-in response. It is
computed from the settings on each request, not stored. Other modules read it through the Identity contracts, never
from claims ([ADR-0041](0041-current-member-through-identity-contracts.md)).

## Consequences

- **Better:** no new configuration or migration; swapping the two variables swaps the people on the next request.
- **Worse / accepted cost:** meaning by position must be documented (deploy guide); a third e-mail may sign in as a
  guest that no section picks.

## How it is checked

`FamilyAllowlist` unit tests; Identity integration tests for `person` on `/me`.

## Revisit when

- The family grows past two named people (then option B or C).

## History

| Date | Change |
| --- | --- |
| 2026-11-27 | Accepted. Was backend ADR 0038. |
| 2026-12-01 | Rewritten in the full ADR template; renumbered. |
