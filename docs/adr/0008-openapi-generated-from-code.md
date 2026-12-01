# ADR-0008: The OpenAPI document is generated from the code and committed

| | |
| --- | --- |
| **Status** | Accepted |
| **Date** | 2026-11-16 |
| **Decided by** | the owner |
| **Area** | backend · API contract |
| **Related** | [ADR-0029](0029-typed-client-from-openapi.md), [ADR-0052](0052-one-documentation-folder.md), quality target MOD2 |

## Context

The web app and the API live in one repository but are built separately. If the API description is written by hand
it drifts from the real endpoints, and the web app calls an endpoint that no longer exists or sends the wrong shape;
the error shows only in production. The web app should get compile errors instead.

## Decision drivers

1. **MOD2** — a contract break is red in the same pull request.
2. **One source of truth** — the code, not a second document.
3. **Reviewable** — a contract change is visible as a diff.

## Options considered

| Option | Effort | Meets the drivers | Main risk |
| --- | --- | --- | --- |
| **A. Generate `docs/contracts/openapi.json` on every build (`Microsoft.Extensions.ApiDescription.Server`), commit it, CI fails on drift** | metadata on each endpoint | 1 ✅ 2 ✅ 3 ✅ | endpoint metadata must be complete |
| B. Hand-written OpenAPI YAML, code generated from it | a spec per endpoint | 1 ⚠️ 2 ⚠️ 3 ✅ | generated server code fights the Minimal API style |
| C. No document; the web app writes its own types | none | 1 ❌ 2 ❌ 3 ❌ | silent drift |
| D. Generate at runtime only (`/openapi/v1.json`), not committed | small | 1 ⚠️ 2 ✅ 3 ❌ | no diff in review; the web app needs a running API |

## Decision

**Option A.** `Host.Api` writes `docs/contracts/openapi.json` on every build. Every endpoint declares `WithName`
(unique camelCase operation id), `WithSummary`, `Produces<T>` for each body and `ProducesProblem`. The file is
committed; the API workflow runs `git diff --exit-code` on it after the build. The web app generates its TypeScript
types from it ([ADR-0029](0029-typed-client-from-openapi.md)). Merge order for a contract change: API, regenerate the
web client, web.

## Consequences

- **Better:** the contract is always the real API; a breaking change is a visible diff; the web app's type check
  fails at once.
- **Worse / accepted cost:** a few lines of metadata per endpoint.

## How it is checked

CI drift check in `.github/workflows/api.yml`; `OpenApiDocumentTests` (`Every_Operation_HasAUniqueCamelCaseId_AndASummary`,
`Numbers_AreNotAlsoStrings`, `Every_Error_IsAProblemResponse`, `Every_SuccessWithABody_HasASchema`, …);
`ContractSchemaNameTests`.

## Revisit when

- A second consumer (the MCP server, a mobile app) needs a versioned contract: then version the document instead of
  replacing the approach.

## History

| Date | Change |
| --- | --- |
| 2026-11-16 | Accepted (from the template). Was backend ADR 0008. |
| 2026-11-30 | The document moved to the root `docs/contracts/` ([ADR-0052](0052-one-documentation-folder.md)). |
| 2026-12-01 | Rewritten in the full ADR template; renumbered. |
