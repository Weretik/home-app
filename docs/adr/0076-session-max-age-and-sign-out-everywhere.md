# ADR-0076: A session ends 90 days after sign-in at the latest; a member can sign out everywhere

| | |
| --- | --- |
| **Status** | Accepted; amends [ADR-0057](0057-google-sign-in-with-server-sessions.md) |
| **Date** | 2026-11-28 |
| **Decided by** | the owner |
| **Area** | backend + web · Identity, security |
| **Related** | [review F5](../architecture-review/fixes.md#f5-a-session-never-ends-while-it-is-used-no-sign-out-everywhere-no-csp), [ADR-0068](0068-sign-in-gate-with-google-button-and-bearer-token.md), quality target SEC2 |

## Context

A session lived 30 days after its last use and slid on every use ([ADR-0057](0057-google-sign-in-with-server-sessions.md)),
so a token in regular use never expired. A copied token, or a phone lost while signed in, kept full access until the
member signed out on that very device, which they no longer have. This is finding F5 of the
[2026-11-27 architecture review](../architecture-review/2026-11-27-review-before.md).

## Decision drivers

1. **SEC2** — the harm of a stolen token is limited in time, and a lost device can be closed from another one.
2. **Sign in rarely** — a family member should not sign in every week.
3. **Small change** — no schema change, no second token.

## Options considered

| Option | Effort | Meets the drivers | Main risk |
| --- | --- | --- | --- |
| **A. Keep the 30-day slide, cap it at 90 days after sign-in; «sign out everywhere» for the member** | ~4 h | 1 ✅ 2 ✅ (one sign-in a quarter) 3 ✅ | a stolen token works up to 90 days unless revoked |
| B. A shorter slide (7 days) | ~1 h | 1 ⚠️ 2 ❌ 3 ✅ | sign in after every week off |
| C. Refresh tokens with rotation | ~2 days | 1 ✅ (detects a copy) 2 ✅ 3 ❌ | a second token, storage and races in the web app |
| D. Keep the sliding session | none | 1 ❌ 2 ✅ 3 ✅ | a stolen token in use never ends |

## Decision

**Option A.**

- **An upper limit.** A session still slides 30 days after its last use, but never past 90 days after the sign-in
  (`Session.MaxAge`, `EndsAtLatestUtc`). `IsActiveAt` checks both, so older sessions are capped too.
- **Sign out everywhere.** `POST /api/identity/sign-out-everywhere` (`signOutEverywhere`) revokes every active session
  of the signed-in member, the calling one included, in one save. Another member's sessions stay. A token already gone
  answers `401`. The rate limit is `PublicWrite`, as for sign-out.
- The web profile offers «Вийти на всіх пристроях» after a confirmation. Unlike «Вийти» it is not best effort: if the
  server does not confirm, the device stays signed in and the error is shown.

## Consequences

- **Better:** a lost phone is closed from any other device in two taps; no token lives longer than 90 days.
- **Worse / accepted cost:** every device signs in again at least once every 90 days (one tap).
- **Follow-up work:** the token stays in `localStorage`; a Content Security Policy is still to do (the rest of F5).

## How it is checked

Unit tests of `Session.IsActiveAt` and the cap; integration tests of `sign-out-everywhere` (own sessions revoked, the
partner's kept); web tests of the profile action.

## Revisit when

- The API gets outside clients with their own tokens (then option C), or the CSP is added.

## History

| Date | Change |
| --- | --- |
| 2026-11-28 | Accepted (review F5, #55). Was backend ADR 0046. |
| 2026-12-01 | Rewritten in the full ADR template; renumbered. |
