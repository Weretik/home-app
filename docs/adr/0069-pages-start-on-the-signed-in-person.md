# ADR-0069: Pages start on the signed-in person; switching by hand stays

| | |
| --- | --- |
| **Status** | Accepted; supersedes the «хто я» part of [ADR-0051](0051-live-shared-list-with-optimistic-ticks-and-polling.md) |
| **Date** | 2026-11-27 |
| **Decided by** | the owner |
| **Area** | web · navigation, identity |
| **Related** | [spec web/identity/002](../specs/web/identity/002-signed-in-person-and-profile/README.md), [ADR-0059](0059-allowlist-position-says-who-the-member-is.md), [ADR-0068](0068-sign-in-gate-with-google-button-and-bearer-token.md) |

## Context

Since sign-in the app knows who is using it, and the API says which member it is (`person` on `GET /api/identity/me`,
[ADR-0059](0059-allowlist-position-says-who-the-member-is.md)). Three places still asked by hand: Shopping «Я» (per
device in `localStorage`), the to-do filter «Кому» (`?who=`) and the gift filter «Для кого» (`?recipient=`). The owner
asked that each page start on whoever signed in and that switching by hand stays. Features never import each other.

## Decision drivers

1. **Start on me** in Покупки, Справи and Подарунки.
2. **Links still win** — a shared link shows what it says.
3. **Feature isolation** — the member is read from `platform/`.

## Options considered

| Option | Meets the drivers | Main risk |
| --- | --- | --- |
| **A. `useSignedInPerson()` in `platform/client/member-api.ts`; URL param wins, default is the signed-in person, «Усі» writes `all`** | 1 ✅ 2 ✅ 3 ✅ | a link without the param opens differently per member |
| B. Keep the manual choice per device | 1 ❌ 2 ✅ 3 ✅ | — |
| C. Store the default in the identity feature and import it | 1 ✅ 2 ✅ 3 ❌ | features import each other |

## Decision

**Option A.**

- `src/platform/client/member-api.ts`: `useCurrentMember()` (key `['identity','me']`, never stale during a session) and
  `useSignedInPerson()`.
- Shopping «Я»: a hand-picked person is kept in `sessionStorage` per signed-in e-mail; otherwise the signed-in person.
- Todos «Кому» and Gifts «Для кого»: the URL wins; without it the list shows the signed-in person; «Усі» and «Скинути
  фільтр» write `who=all` / `recipient=all`. Deep links resolve against the whole list.
- A profile page (`/profile`, from the avatar) shows the member, who they are, their Telegram chat and «Вийти».

## Consequences

- **Better:** each person opens on their own items; quick adds start on that person.
- **Worse / accepted cost:** a link that must show everyone carries `all`; the old `localStorage` key is no longer read
  and left in place.

## How it is checked

Tests of `useSignedInPerson` and of the filter defaults in Todos, Gifts and Shopping.

## Revisit when

- The family grows past two named people.

## History

| Date | Change |
| --- | --- |
| 2026-11-27 | Accepted. Was web ADR 0016. |
| 2026-12-01 | Rewritten in the full ADR template; renumbered. |
