# ADR-0003: Business rules return `Result` with a typed `Error`; exceptions are for bugs and outages

| | |
| --- | --- |
| **Status** | Accepted |
| **Date** | 2026-11-16 |
| **Decided by** | the owner |
| **Area** | backend · error handling |
| **Related** | [ADR-0009](0009-mediator-pipeline.md), [ADR-0021](0021-every-rule-checked-by-a-test.md), [docs/rules/backend.md](../rules/backend.md) |

## Context

A use case has expected failures: a record is not found, a name is taken, a version is stale, a limit has no
categories. If they are thrown as exceptions, the method signature does not show them, every endpoint needs its own
`try/catch` and status mapping, and a stack trace is built for an ordinary answer. The web app needs stable error codes
and field names to show Ukrainian messages next to the right input.

.NET has no built-in `Result` type for this: ASP.NET Core's `Results`/`TypedResults` build HTTP responses, and
`ProblemDetails` is only the response format. A library (FluentResults, ErrorOr, Ardalis.Result) or a small own type
are the choices.

## Decision drivers

1. **Visible failures** — what can go wrong is in the signature and tested as a value.
2. **One mapping** — one place turns a failure into an HTTP status and an RFC 9457 problem response.
3. **Stable codes** — the web app can rely on `code` and per-field messages.
4. **No extra dependency** for ~100 lines of code; the Domain references no package.

## Options considered

| Option | Effort to build | Meets the drivers | Main risk |
| --- | --- | --- | --- |
| **A. Own `Result`, `Result<T>`, `Error`, `ErrorType` in `BuildingBlocks.Domain`, one `ToHttpResult` mapping** | ~4 files, ~150 lines | 1 ✅ 2 ✅ 3 ✅ 4 ✅ | own code to maintain |
| B. A library (ErrorOr, FluentResults, Ardalis.Result) | a package, adapters for the mapping | 1 ✅ 2 ✅ 3 ✅ 4 ❌ | the Domain depends on a third-party package and its upgrades |
| C. Domain exceptions (`NotFoundException`, `ConflictException`) caught by a filter | least code | 1 ❌ 2 ✅ 3 ⚠️ 4 ✅ | failures invisible in signatures; control flow by exceptions |

## Decision

**Option A.**

- `Result` / `Result<T>` carry success or an `Error` with a stable `Code`, a `Message`, optional per-field messages
  and an `ErrorType`: `Validation` → 400, `Unauthorized` → 401, `Forbidden` → 403, `NotFound` → 404,
  `Conflict` → 409 (`BuildingBlocks.Api/Problems/ErrorProblems.cs`).
- Domain factories and methods (`Create`, `Rename`, …) and every handler return a `Result`.
- Endpoints call `ToHttpResult()`; the response is a `ProblemDetails` with `code` and `errors`.
- Exceptions remain for the unexpected (database down, a bug) and are turned into a 500 problem once, by
  `GlobalExceptionHandler`.

A beats B on driver 4 at almost no cost: the type is small and stable. C fails driver 1.

## Consequences

- **Better:** every expected failure is tested like any other value (112 typed errors in the modules today); the
  web app reads `code` and field errors the same way for every endpoint.
- **Worse / accepted cost:** handlers check results explicitly (`if (result.IsFailure) return result.Error;`); a little
  more code than throwing.

## How it is checked

`HandlerRulesTests.Business_Rules_ReturnResults_InsteadOfThrowing` (no `throw` in handlers and domain except for
guarded bugs), `UseCaseRulesTests.Every_UseCase_ReturnsAResult`, `OpenApiDocumentTests.Every_Error_IsAProblemResponse`.

## Revisit when

- .NET ships a standard result type that ASP.NET Core maps to problem responses by itself.

## History

| Date | Change |
| --- | --- |
| 2026-11-16 | Accepted (from the template). Was backend ADR 0003. |
| 2026-12-01 | Rewritten in the full ADR template; renumbered into the single series. |
