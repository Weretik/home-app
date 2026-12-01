# ADR-0061: Other modules learn who is signed in only through `Identity.Contracts`

| | |
| --- | --- |
| **Status** | Accepted |
| **Date** | 2026-11-27 |
| **Decided by** | the owner |
| **Area** | backend · module boundaries, security |
| **Related** | [ADR-0002](0002-module-projects-and-contracts.md), [ADR-0057](0057-google-sign-in-with-server-sessions.md), [ADR-0059](0059-allowlist-position-says-who-the-member-is.md), [ADR-0060](0060-notes-module-model.md) |

## Context

Until the Notes module no module needed to know who sends a request: Identity closed every endpoint and nothing more.
Notes records who wrote and who last changed a note. The session's claims are an Identity detail (claim names, the
allowlist order that says which member it is), and a module may use another only through its `Contracts`.

## Decision drivers

1. **Module boundaries** — no module depends on how sign-in works.
2. **Testable** — the current member can be replaced in tests.
3. **Safe outside a request** — background work has no member.

## Options considered

| Option | Meets the drivers | Main risk |
| --- | --- | --- |
| **A. `ICurrentMember` in `Identity.Contracts`, implemented in `Identity.Api` over the session principal** | 1 ✅ 2 ✅ 3 ✅ (`null` outside a request) | — |
| B. Each module reads `HttpContext.User` claims | 1 ❌ 2 ⚠️ 3 ⚠️ | claim names spread over modules |
| C. Pass the member in every command from the endpoint | 1 ⚠️ 2 ✅ 3 ✅ | every endpoint repeats the lookup |

## Decision

**Option A.**

- `Identity.Contracts` exposes `ICurrentMember.Get()` returning `SignedInMember?` (`Email`, `Name`, `Person`), where
  `HouseholdPerson` names member A or member B.
- `Identity.Api` implements it (scoped) over `IHttpContextAccessor` and the session principal; the person comes from
  the allowlist order. It returns `null` for the scheduler and deploy check keys and outside a request.
- Modules map `HouseholdPerson` to their own person enum in `Application` and never read claims themselves.

## Consequences

- **Better:** any module can record or filter by the signed-in person without knowing how sign-in works.
- **Worse / accepted cost:** background work (outbox handlers, the scheduler) has no member, so a module must not require
  one there.

## How it is checked

`ModuleBoundaryTests.Only_TheIdentityModule_ReadsClaims` (no `System.Security.Claims` outside Identity).

## Revisit when

- Roles or per-member permissions are needed (extend the contract, do not read claims).

## History

| Date | Change |
| --- | --- |
| 2026-11-27 | Accepted. Was backend ADR 0040. |
| 2026-12-01 | Rewritten in the full ADR template; renumbered. |
