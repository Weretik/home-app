# ADR-NNNN: <the decision in one line, as a statement>

<!-- Write an ADR only for a decision that is hard to reverse, crosses modules or both halves, or sets a module, an
external system, hosting, security, the system's data model, a way of running work, or a rule CI enforces. A choice
inside one module or one screen goes to the «Design decisions» section of its module page or of the web docs
(see README.md). -->

| | |
| --- | --- |
| **Status** | Proposed / Accepted / Superseded by [ADR-NNNN](NNNN-....md) / Deprecated |
| **Date** | YYYY-MM-DD (the day it was decided) |
| **Decided by** | the owner (with whom, if anyone) |
| **Area** | repository / backend / web, and the part: modules, data, security, hosting, UI, … |
| **Related** | quality targets, other ADRs, the spec, the review finding |

## Context

The problem in plain words: what happens today, what goes wrong or what is missing, and why it has to be decided now.
State the facts with numbers (users, requests, rows, money, time) and the constraints that cannot move (free hosting,
one developer, a family of users, the template rules).

## Decision drivers

What the options are judged by, most important first. Each driver points to a quality target with its threshold, or is
a stated constraint.

1. **<target id or constraint>** — <the threshold, for example "API P95 ≤ 0.4 s", "0 ₴ on top of the database">.
2. …

## Options considered

| Option | Cost per month | Effort to build | Effort to run | Meets the drivers | Main risk |
| --- | --- | --- | --- | --- | --- |
| **A. <name>** | 0 ₴ | ~N h | none | 1 ✅ 2 ✅ 3 ⚠️ | … |
| B. <name> | … | … | … | … | … |
| C. Do nothing / keep as is | … | … | … | … | … |

### A. <name>

- **Good:** …
- **Bad:** …

### B. <name>

- **Good:** …
- **Bad:** …

## Decision

**Option A.** What exactly is done, where it lives in the code, and what it applies to. Then the reason: which drivers
decided it and why the other options lost.

## Consequences

- **Better:** what improves, with numbers where possible.
- **Worse / accepted cost:** what gets harder or stays a risk, and why that is acceptable.
- **Follow-up work:** anything this decision makes necessary later.

## How it is checked

The test, CI check, review step or measurement that proves the code still follows this decision. A decision that no
check can follow says so and why.

## Revisit when

Concrete conditions that reopen the decision, for example "a third user", "data passes 1 GB a month", "the free tier
is withdrawn".

## History

| Date | Change |
| --- | --- |
| YYYY-MM-DD | Accepted. |
