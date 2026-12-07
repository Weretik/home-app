# ADR-0029: The web app calls the API only through a typed client generated from the contract

| | |
| --- | --- |
| **Status** | Accepted |
| **Date** | 2026-11-26 |
| **Decided by** | the owner |
| **Area** | web · API access |
| **Related** | [ADR-0008](0008-openapi-generated-from-code.md), [ADR-0030](0030-feature-folders-checked-in-ci.md), quality target MOD2 |

## Context

Hand-written request types drift from the API and break at runtime instead of at build time. The backend generates its
OpenAPI document from the code ([ADR-0008](0008-openapi-generated-from-code.md)), so the web app can generate its types
from it.

## Decision drivers

1. **MOD2** — a contract change breaks the web build in the same pull request.
2. **Checked paths, parameters and bodies** by the compiler.
3. **One way to call the API** — no raw `fetch` in screens.
4. **Small runtime** — a client of a few kB.

## Options considered

| Option | Meets the drivers | Main risk |
| --- | --- | --- |
| **A. `openapi-typescript` types + `openapi-fetch` client, generated file committed, CI fails on drift** | 1 ✅ 2 ✅ 3 ✅ 4 ✅ (~6 kB) | — |
| B. A generated SDK (orval, openapi-generator) with hooks | 1 ✅ 2 ✅ 3 ✅ 4 ⚠️ | heavy generated code, own conventions |
| C. Hand-written types and `fetch` | 1 ❌ 2 ❌ 3 ❌ 4 ✅ | silent drift |

## Decision

**Option A.** `npm run contracts:generate` turns `../docs/contracts/openapi.json` into
`src/api-client/generated/` with `openapi-typescript`; the API is called only through the `openapi-fetch` client
created in `src/platform/client/api.ts`, from each feature's `*-api.ts`. The generated file is committed; CI regenerates
it and fails when it differs. Screens never use raw `fetch` (ESLint forbids the global outside `src/api-client/`).

## Consequences

- **Better:** a backend contract change breaks the web build where it matters; paths and bodies are type-checked.
- **Worse / accepted cost:** the client must be regenerated after every backend contract change; merge order is API,
  then the regenerated client, then web.

## How it is checked

The web workflow (`contracts:generate` then `git diff --exit-code`); ESLint `no-restricted-globals` for `fetch`;
`npm run architecture:structure` (only `platform/` and `*-api.ts` import the client).

## Revisit when

- The API gets a second version of its contract, or another consumer shares the client.

## History

| Date | Change |
| --- | --- |
| 2026-11-26 | Accepted. Was web ADR 0003. |
| 2026-12-01 | Rewritten in the full ADR template; renumbered. |
