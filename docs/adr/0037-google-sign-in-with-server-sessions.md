# ADR-0037: Google sign-in for the family, server-side sessions, every endpoint closed by default

| | |
| --- | --- |
| **Status** | Accepted; supersedes [ADR-0017](0017-expenses-open-until-identity.md); amended by [ADR-0045](0045-separate-deploy-check-key.md) (deploy check key) and [ADR-0049](0049-session-max-age-and-sign-out-everywhere.md) (90-day cap, sign out everywhere) |
| **Date** | 2026-11-27 |
| **Decided by** | the owner |
| **Area** | backend · Identity module, security |
| **Related** | [spec identity/001](../specs/backend/identity/001-google-sign-in/README.md), [module page](../modules/identity.md), [ADR-0046](0046-sign-in-gate-with-google-button-and-bearer-token.md), quality targets SEC1, SEC2, COST1 |

## Context

The site served the family's expenses, savings, gifts, to-dos and shopping list without sign-in
([ADR-0017](0017-expenses-open-until-identity.md)): anyone who found the API address could read and change them. On
2026-11-27 the owner asked for sign-in. Constraints: only the family members, both with Google accounts; everything
free; the web app (Static Web Apps) and the API (App Service) are on different sites, so a cookie set by the API is a
third-party cookie that Safari and Chrome block; the Telegram webhook, the scheduler and the deploy checks call the API
without a person.

## Decision drivers

1. **SEC1** — 100 % of requests without a session get 401, except a short, tested list.
2. **SEC2** — a session can be ended on the server; removing an e-mail locks that person out at once.
3. **COST1** — free.
4. **Works across sites** on iPhone Safari and Chrome.
5. **Allowlist and rules in code and tests**, not only in a portal.

## Options considered

| Option | Cost | Meets the drivers | Main risk |
| --- | --- | --- | --- |
| **A. Google sign-in once, then a server session with an opaque bearer token in a new Identity module** | 0 ₴ | 1 ✅ 2 ✅ 3 ✅ 4 ✅ 5 ✅ | token in `localStorage` on the device |
| B. Static Web Apps / App Service built-in auth (Easy Auth) | custom Google provider and roles need SWA Standard (~$9) | 1 ✅ 2 ⚠️ 3 ❌ 4 ❌ (cookie on the API's domain) 5 ❌ | allowlist in the portal, outside tests |
| C. Send the Google ID token with every request | 0 ₴ | 1 ✅ 2 ❌ (nothing to end) 3 ✅ 4 ✅ 5 ✅ | the token lives 1 h; silent re-prompts |
| D. Own signed JWT after Google sign-in | 0 ₴ | 1 ✅ 2 ❌ (no per-session revoke without a deny list) 3 ✅ 4 ✅ 5 ✅ | a signing key to keep and rotate |
| E. Microsoft Entra External ID | free up to 50 000 users | 1 ✅ 2 ✅ 3 ✅ 4 ✅ 5 ⚠️ | a tenant and app registration to run for two people |

## Decision

**Option A.**

- Module `Identity` (five projects, schema `identity`, table `sessions`) owns sign-in, sign-out, the current member and
  the authentication of every request.
- `POST /api/identity/sign-in` takes the Google ID token, verified by `Google.Apis.Auth` against
  `Identity:Google:ClientId`; the e-mail must be verified and on `Identity:AllowedEmails`. No client secret. Without a
  client id sign-in answers 409 and the site stays closed. Rate limit `sign-in`: 5 a minute per address.
- Sessions: an opaque 32-byte random token stored only as its SHA-256 hash; 30 days after the last use (sliding, written
  at most once an hour); `POST /api/identity/sign-out` revokes the current one. Every request also re-checks the
  allowlist.
- Closed by default: the fallback authorization policy requires an authenticated user, so every endpoint of every
  module, new ones included, needs a session. The few anonymous ones (`/health`, `/api/system/status`, sign-in, the
  ticks and the Telegram webhook with their secret headers) say `.AllowAnonymous()` in their own file and are listed
  with a reason in an architecture test.
- Both members may do everything; no roles.

## Consequences

- **Better:** data is unreadable without an allowlisted Google account; rate limits stay as a second line.
- **Worse / accepted cost:** one indexed session lookup per request; the web app keeps the token in `localStorage`
  ([ADR-0046](0046-sign-in-gate-with-google-button-and-bearer-token.md)), so a script injected into the site could read
  it (no Content Security Policy yet, review F5). Integration tests sign in through the real endpoint with a fake
  Google verifier.
- **Changed later:** the deploy check got its own read-only key ([ADR-0045](0045-separate-deploy-check-key.md));
  sessions got a 90-day cap and sign out everywhere ([ADR-0049](0049-session-max-age-and-sign-out-everywhere.md)).

## How it is checked

`AuthorizationRulesTests` (`Only_TheListedEndpoints_AreAnonymous`, `Nothing_ProtectsOrOpens_AnEndpoint_ExceptTheFallbackPolicy_AndThatList`,
`The_IdentityModule_SetsTheFallbackPolicy`), `ModuleBoundaryTests.Only_TheIdentityModule_ReadsClaims`,
`IdentityProtectionApiTests.Every_Read_NeedsASession`, the deploy's 401 check.

## Revisit when

- A third person needs access with fewer rights (roles), or Google sign-in stops working for a member.

## History

| Date | Change |
| --- | --- |
| 2026-11-27 | Accepted; closed the reserved backend number 0009. Was backend ADR 0037 (sign-in). |
| 2026-11-27 | Deploy check moved to its own key (ADR-0045). |
| 2026-11-28 | 90-day cap and sign out everywhere (ADR-0049). |
| 2026-12-01 | Rewritten in the full ADR template; renumbered (the old number 0037 was shared with another record). |
