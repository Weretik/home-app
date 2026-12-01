# ADR-0009: Source-generated Mediator with logging and validation behaviors

| | |
| --- | --- |
| **Status** | Accepted |
| **Date** | 2026-11-16 |
| **Decided by** | the owner |
| **Area** | backend · use cases |
| **Related** | [ADR-0003](0003-result-and-typed-errors.md), [ADR-0058](0058-ukrainian-user-facing-texts.md), [ADR-0065](0065-telemetry-in-application-insights.md) |

## Context

Endpoints should stay thin: bind the request, send a command or query, map the result. Steps that every use case needs
(logging and input validation with Ukrainian messages) should run the same way everywhere without being repeated in
each handler. The popular MediatR library became commercial in 2025 and uses reflection at runtime.

## Decision drivers

1. **Thin endpoints, uniform steps** — validation and logging in one place.
2. **Compile-time safety** — a command without a handler is a build error.
3. **Free and fast** — no paid licence, no reflection on the hot path (PERF1).
4. **Validation returns a `Result`** — not an exception ([ADR-0003](0003-result-and-typed-errors.md)).

## Options considered

| Option | Cost | Meets the drivers | Main risk |
| --- | --- | --- | --- |
| **A. `Mediator` (martinothamar, source-generated, MIT) with `LoggingBehavior` and `ValidationBehavior`** | 0 | 1 ✅ 2 ✅ 3 ✅ 4 ✅ | a smaller library than MediatR |
| B. MediatR | paid licence for new versions | 1 ✅ 2 ❌ 3 ❌ 4 ✅ | licence and reflection |
| C. No mediator: endpoints call handler classes directly, validation by an endpoint filter | 0 | 1 ⚠️ 2 ✅ 3 ✅ 4 ✅ | cross-cutting steps tied to HTTP; the scheduler and digests could not reuse them |

## Decision

**Option A.** Endpoints send commands and queries through `Mediator` 3 (`Mediator.SourceGenerator`). Two pipeline
behaviors in `BuildingBlocks.Application/Pipeline` wrap every handler: `LoggingBehavior` (name, duration, outcome),
then `ValidationBehavior` (FluentValidation; a failure returns a `Validation` result with field messages before the
handler runs). Every use case with input has a validator; messages are Ukrainian ([ADR-0058](0058-ukrainian-user-facing-texts.md)).

## Consequences

- **Better:** handlers contain only the use case; a missing handler fails the build; no reflection per request.
- **Worse / accepted cost:** one more package; a request record per use case.

## How it is checked

`UseCaseRulesTests` (`Every_UseCase_WithInput_HasAValidator`, `Every_UseCase_ReturnsAResult`, folder and naming rules),
`EndpointRulesTests.An_Endpoint_NeverBindsACommandOrAQuery_FromHttp`, `ValidationBehaviorTests`.

## Revisit when

- The library stops being maintained, or .NET adds a built-in request pipeline for non-HTTP use cases.

## History

| Date | Change |
| --- | --- |
| 2026-11-16 | Accepted (from the template). Was backend ADR 0010 (number 0009 was reserved and then decided in ADR-0057). |
| 2026-12-01 | Rewritten in the full ADR template; renumbered. |
