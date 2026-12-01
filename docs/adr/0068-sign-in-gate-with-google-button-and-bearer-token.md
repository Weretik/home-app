# ADR-0068: A sign-in gate with the Google button, and the session token as a bearer header from `localStorage`

| | |
| --- | --- |
| **Status** | Accepted; the Content Security Policy is still open ([review F5](../architecture-review/fixes.md#f5-a-session-never-ends-while-it-is-used-no-sign-out-everywhere-no-csp)) |
| **Date** | 2026-11-27 |
| **Decided by** | the owner |
| **Area** | web · sign-in, security |
| **Related** | [spec web/identity/001](../specs/web/identity/001-sign-in/README.md), [ADR-0057](0057-google-sign-in-with-server-sessions.md), [ADR-0076](0076-session-max-age-and-sign-out-everywhere.md), quality targets SEC1, SEC2 |

## Context

The API requires a signed-in family member for everything ([ADR-0057](0057-google-sign-in-with-server-sessions.md)).
The web app (Static Web Apps) and the API (App Service) are on different sites, so a cookie set by the API would be a
third-party cookie that Safari and Chrome block. The family mostly uses phones and should sign in once per device, not
every hour.

## Decision drivers

1. **Works on iPhone Safari and Chrome** across sites.
2. **Sign in once per device.**
3. **One place knows about sign-in** — other features never see the token.
4. **SEC2** — a stolen token can be ended.

## Options considered

| Option | Meets the drivers | Main risk |
| --- | --- | --- |
| **A. Google Identity Services button → API session token kept in `localStorage`, sent as `Authorization: Bearer`; a gate around all routes** | 1 ✅ 2 ✅ 3 ✅ 4 ✅ (sign-out, allowlist, since ADR-0076 sign out everywhere) | readable by a script injected into the site |
| B. HttpOnly cookie from the API | 1 ❌ (third-party cookie blocked) 2 ✅ 3 ✅ 4 ✅ | needs one domain for both (a custom domain) |
| C. Token in memory only | 1 ✅ 2 ❌ (sign in on every open) 3 ✅ 4 ✅ | annoying on a phone |
| D. Token in IndexedDB or a service worker | 1 ✅ 2 ✅ 3 ✅ 4 ✅ | as readable by injected script as A, more code |

## Decision

**Option A.**

- Google Identity Services renders «Sign in with Google» (script `accounts.google.com/gsi/client`, loaded only on the
  sign-in screen, `auto_select` on except right after «Вийти»). The ID token goes once to `POST /api/identity/sign-in`;
  the app keeps only the API's session token.
- The token lives in `localStorage` (`home.session`) behind `src/platform/session/session.ts`; the session middleware
  adds `Authorization: Bearer` to every call; a 401 while a token is stored clears it and shows «Сесія закінчилась».
- `SessionGate` (in `features/identity`) wraps all routes: no token → the sign-in screen at the same URL, so the page
  opened is shown after sign-in. No `/sign-in` route.
- Signing in or out clears the whole query cache.
- The Google client id is public (`VITE_GOOGLE_CLIENT_ID`).

## Consequences

- **Better:** no cookies, no CSRF exposure (the API trusts only the header); other features never see the token.
- **Worse / accepted cost:** any script on the site can read the token. The site runs only its own bundle and Google's
  script; a Content Security Policy is still to add (F5). A stolen token is ended by «Вийти», «Вийти на всіх пристроях»
  or by removing the e-mail.

## How it is checked

Session store and middleware tests; gate tests with a stored token or a fake Google script (the real one is never
loaded in tests).

## Revisit when

- The site gets a custom domain shared with the API (then an HttpOnly cookie, option B), or the CSP is added (F5).

## History

| Date | Change |
| --- | --- |
| 2026-11-27 | Accepted. Was web ADR 0015. |
| 2026-11-28 | Sign out everywhere added (ADR-0076). |
| 2026-12-01 | Rewritten in the full ADR template; renumbered. |
