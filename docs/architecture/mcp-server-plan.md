# MCP server plan

The plan for the home-app MCP server: manage the family data from Claude (read the month summary, add an expense,
update the shopping list). It is a plan, not a decision: every step below becomes a specification first
([ADR-0015](../adr/0015-sdd-first-feature-delivery.md)), and the lasting choices (hosting of the endpoint, sign-in for
the connector, the interface) get their own ADR when they are made.

home-app is also the learning ground for AI features in the owner's other products, so the plan favours small steps
that can be shown and reviewed one by one.

## Principles

- The MCP endpoint is one more thin host over the existing modules. It calls module commands and queries through
  their `Contracts`; business rules, validation and the family-member check are not copied into it.
- Every call runs with the rights of the signed-in family member, never with a service key
  ([ADR-0045](../adr/0045-separate-deploy-check-key.md) already says a service identity is a new decision).
- Reads first. Writes follow the existing rules: `Idempotency-Key`, outbox, one transaction.
- The endpoint has its own rate limit policy and writes an audit line for each tool call (who, tool, when, result).
- The model is paid by the member's own Claude subscription: the project pays no AI bill ([quality target COST1](quality-targets.md)).

## Steps

| Step | What | Result |
| --- | --- | --- |
| 1 | Specification: tools, rights, sign-in for the connector (claude.ai needs OAuth; a static bearer works only in Claude Code), hosting on the Azure free plan, rate limit decision, threat model | SDD and ADRs |
| 2 | Read-only server, Streamable HTTP, a few tools (month summary, shopping list, open to-dos) | members read their data from Claude |
| 3 | Write tools as small, safe actions (add an expense, tick a shopping item) with idempotency and an audit line | members change data from Claude |
| 4 | **MCP Apps** (planned, see below) | a few tools show a small interface inside the chat |
| 5 | Architecture audit, docs and maps, case study | the step is closed by the delivery order |

## Step 4: MCP Apps

[MCP Apps](https://github.com/modelcontextprotocol/ext-apps) is an official MCP extension (stable specification
2026-01-26). A tool points to a small HTML page (`ui://` resource); Claude shows it in a sandbox inside the chat, and
the page can call the server's tools again. It is free and open (Apache 2.0); the cost is one HTML view per screen,
its tests and a security review.

Planned views, each only after its text-only tool works:

| View | Tool | Why a page and not text |
| --- | --- | --- |
| New expense preview | add-expense tool | the member sees amount, category and date, and presses «Додати» instead of typing a confirmation |
| Month summary | month summary tool | limits against spending as bars, the carry-over visible at a glance |
| Shopping list | shopping list tool | tick items in the chat; the page calls the existing tick tool |

Conditions:

- Every tool keeps a text result for clients without MCP Apps; the server checks the client capability.
- The page has no network access (empty CSP), shows tool data with `textContent` only and calls tools with the
  member's own token; page-only tools are hidden from the model (`visibility: ["app"]`).
- UI text is Ukrainian ([ADR-0038](../adr/0038-ukrainian-user-facing-texts.md)).
- The .NET package `ModelContextProtocol.Extensions.Apps` is experimental: pin the version, record the choice in an ADR.
- Tests: page logic with a fake host, server tests for `_meta.ui` and the text fallback, and one manual check in
  Claude with the date written down.
- Whether Claude renders the page for a self-added custom connector is not confirmed in Anthropic's announcement:
  check it with a small test view before step 4 is specified in full.

Knowledge base: [obsidian AIIntegration D56](https://github.com/Weretik/obsidian) (decision, build steps, security, tests).
