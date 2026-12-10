# ADR-0055: Identity is the OAuth 2.1 server for MCP clients, and a client's token is a family session

| | |
| --- | --- |
| **Status** | Accepted |
| **Date** | 2026-12-10 |
| **Decided by** | the owner |
| **Area** | backend · Identity, security |
| **Related** | [spec platform/003](../specs/backend/platform/003-mcp-server/README.md), [ADR-0054](0054-mcp-tools-served-by-each-module.md), [ADR-0037](0037-google-sign-in-with-server-sessions.md), [ADR-0049](0049-session-max-age-and-sign-out-everywhere.md), quality targets SEC1, SEC2, SEC3, COST1 |

## Context

A remote MCP server that claude.ai, the phone app or Claude Desktop connect to must be protected with OAuth 2.1: the
server answers `401` with a link to its protected resource metadata (RFC 9728), the client finds the authorization
server, registers itself on the fly (dynamic client registration, RFC 7591), sends the member through a sign-in with
PKCE, and gets an access token. A static key in the client is not an option for these clients.

home-app already signs the family in: Google ID token, an allowlist of two e-mails, and an opaque session token stored
only as a SHA-256 hash, 30 days sliding, 90 days at most, with «sign out everywhere»
([ADR-0037](0037-google-sign-in-with-server-sessions.md), [ADR-0049](0049-session-max-age-and-sign-out-everywhere.md)).
Google itself cannot be the authorization server here: it has no dynamic client registration.

## Decision drivers

1. **SEC1** — only the two family members get in; everyone else gets `401`.
2. **SEC2** — a leaked token is limited in time and can be revoked from another device.
3. **SEC3** — no outside service holds a key that reads family data.
4. **COST1** — 0 ₴.
5. **One sign-in model** — one kind of token, one check, one place to revoke.

## Options considered

| Option | Cost per month | Effort to build | Meets the drivers | Main risk |
| --- | --- | --- | --- | --- |
| **A. Identity as a small OAuth 2.1 server; the token is a session** | 0 ₴ | ~2 days | 1 ✅ 2 ✅ 3 ✅ 4 ✅ 5 ✅ | own security code to get right |
| B. An outside provider (Auth0, Entra ID, WorkOS) | free tiers with limits | ~1 day + accounts | 1 ✅ 2 ⚠️ 3 ⚠️ 4 ⚠️ 5 ❌ | a second identity system; JWTs that the site does not use |
| C. Google as the authorization server | 0 ₴ | — | does not work | no dynamic client registration |
| D. No sign-in, only a secret URL or key | 0 ₴ | ~1 h | 1 ❌ 2 ❌ 3 ❌ | anyone with the URL reads finances and notes |

### A. Own server over sessions

- **Good:** reuses the Google check, the allowlist, the session table, the Bearer handler, `ICurrentMember`, the
  90-day cap and «sign out everywhere». The only new parts are two metadata documents, client registration, the
  «connect Claude» page, one-time codes and the token endpoint.
- **Bad:** OAuth code is security code; it needs careful tests and a review.

### B. Outside provider

- **Good:** a tested implementation.
- **Bad:** a second set of tokens to validate (JWT) beside the sessions, a second place to revoke, a new outside
  account, limits of a free tier.

## Decision

**Option A.**

- **Metadata.** The SDK's MCP authentication scheme serves `/.well-known/oauth-protected-resource` and the challenge;
  Identity serves `/.well-known/oauth-authorization-server`. Only `authorization_code`, only PKCE `S256`, only public
  clients.
- **Registration.** `POST /oauth/register` stores a client and its redirect URIs if every URI's host is on
  `Identity:OAuth:RedirectHosts` (Claude's hosts and the loopback for desktop tools). At most 50 clients.
- **Authorize.** `GET /oauth/authorize` checks the request and shows a page served by the API with the Google button.
  `POST /oauth/authorize/complete` runs the same Google and allowlist check as the site's sign-in and returns the
  client's redirect with a one-time code: random, hashed, 5 minutes, bound to the client, the redirect URI, the PKCE
  challenge and the member.
- **Token.** `POST /oauth/token` checks the code and the verifier and starts an ordinary `Session` with the client's
  name. The access token is the session token. No refresh token: when the session ends, the client signs in again.
- **Limits.** Registration, completion and token use the `SignIn` rate limit. Every OAuth endpoint is anonymous by
  design and listed in `AuthorizationRulesTests`.

## Consequences

- **Better:** Claude works from every client with the family's Google accounts; a Claude token obeys the same lifetime
  and revocation as a browser; no new service, no cost.
- **Worse / accepted cost:** about two days of security-sensitive code; the Google OAuth client needs the API origin
  as a JavaScript origin (a manual step); a client signs in again at most every 90 days.
- **Follow-up work:** the profile page may later list the connected clients; refresh tokens if reconnecting every
  90 days turns out to be annoying.

## How it is checked

Unit tests of the code (one use, expiry, PKCE) and of the redirect allowlist; integration tests of the whole flow
with a fake Google verifier, of a third e-mail refused, of a reused code refused, and of «sign out everywhere» ending a
Claude session; `AuthorizationRulesTests` for the anonymous list. A manual connection from claude.ai and the phone
before the stage is merged.

## Revisit when

- Someone outside the family needs access (then roles and consent screens).
- An MCP client requires refresh tokens or a token format we do not issue.
- The MCP authorization specification changes what clients expect.

## History

| Date | Change |
| --- | --- |
| 2026-12-10 | Accepted. |
