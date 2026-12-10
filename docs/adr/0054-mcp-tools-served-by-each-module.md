# ADR-0054: The API serves MCP at `/mcp`, and each module brings its tools in an optional `<Module>.Mcp` project

| | |
| --- | --- |
| **Status** | Accepted; amends [ADR-0002](0002-module-projects-and-contracts.md) |
| **Date** | 2026-12-10 |
| **Decided by** | the owner |
| **Area** | backend · structure, AI integration |
| **Related** | [spec platform/003](../specs/backend/platform/003-mcp-server/README.md), [ADR-0055](0055-oauth-for-mcp-clients-over-family-sessions.md), quality targets MOD1, MOD2, COST1, SEC1 |

## Context

The owner wants to add and read family data by talking to Claude, from claude.ai, the phone, Claude Desktop and Claude
Code. Those clients reach outside systems only through the Model Context Protocol (MCP): a server lists tools (a name,
a description for the model, a JSON schema of the parameters), and the client's model decides which tool to call.
Thirteen tools over five modules are needed (the spec). home-app is also the owner's practice ground for AI features,
so this decision sets the pattern for the next ones and for the Kedr SEO MCP server.

An MCP server is an **inbound adapter**: an outside client calls the application, as a browser calls a Minimal API
endpoint. It is not infrastructure. Infrastructure holds the outbound adapters, the ones the application calls
(PostgreSQL, Google, Telegram, and later an AI provider through `IChatClient`).

A module today is five projects (`Api`, `Application`, `Contracts`, `Domain`, `Infrastructure`), and a module uses
another one only through its `Contracts` ([ADR-0002](0002-module-projects-and-contracts.md)). Both rules are checked by
architecture tests.

## Decision drivers

1. **Module autonomy** (the owner): a module carries all its entry points with it. Switching a module off, or moving it
   into its own service, is done in one place, with no second module to edit.
2. **MOD2** — the rules stay checked by CI; no exception to the module boundaries.
3. **COST1** — 0 ₴: the same App Service, no second deployable.
4. **MOD1** — a new tool is one method in an obvious place.
5. **Small blast radius of the SDK** — the MCP package is new and changes often; few projects should depend on it.

## Options considered

| Option | Cost per month | Effort to build | Meets the drivers | Main risk |
| --- | --- | --- | --- | --- |
| **A. Optional sixth project `<Module>.Mcp` per module** | 0 ₴ | ~1 h per module + the rule change | 1 ✅ 2 ✅ 3 ✅ 4 ✅ 5 ✅ | five more projects in the solution |
| B. An `Mcp/` folder inside each `<Module>.Api` | 0 ₴ | ~1 h per module | 1 ✅ 2 ✅ 3 ✅ 4 ✅ 5 ⚠️ | every `Api` project depends on the SDK; the agent entry point is hidden among endpoints |
| C. One `Assistant` module with all tools; each module exposes a port in `Contracts` | 0 ₴ | ~1 h per module + ports | 1 ❌ 2 ✅ 3 ✅ 4 ⚠️ 5 ✅ | changing or removing a module also means editing `Assistant` |
| D. One `Mcp` project that references every module's `Application` | 0 ₴ | ~3 h | 1 ❌ 2 ❌ 3 ✅ 4 ✅ 5 ✅ | an exception to the module boundaries |
| E. A separate MCP service calling the REST API | a second app | ~2 days | 1 ⚠️ 2 ✅ 3 ❌ 4 ❌ 5 ✅ | a second deployable and a second sign-in on the free tier |
| F. Do nothing | 0 ₴ | none | — | no Claude access to the data |

### A. Optional sixth project `<Module>.Mcp`

- **Good:** the entry point for agents is a visible layer of its own, next to `Api`. A tool sends the module's own
  commands and queries, so nothing is duplicated and no port is needed. Only these projects reference the SDK.
- **Bad:** the solution grows by five small projects; the five-project rule becomes «five, plus `Mcp` where a module
  has tools».

### B. A folder in `Api`

- **Good:** the least code; no rule changes.
- **Bad:** every module's `Api` depends on the SDK; the line between «HTTP for the site» and «tools for agents» is a
  folder name, not a project reference that tests can check.

### C. An `Assistant` module

- **Good:** all tools in one place; a home for later AI logic.
- **Bad:** six ports and their implementations only to cross the boundary; the module that owns the data no longer
  owns how agents reach it, which breaks driver 1.

### D, E

- D needs a permanent exception to [ADR-0002](0002-module-projects-and-contracts.md); the owner does not accept
  exceptions to architecture rules.
- E costs a second deployable and a network hop, and goes through REST, which the tools do not need.

## Decision

**Option A.**

- **The endpoint.** The host maps one MCP endpoint, `/mcp`, with the official C# SDK `ModelContextProtocol.AspNetCore`:
  Streamable HTTP, stateless. `BuildingBlocks.Api/Mcp` holds the shared setup: the transport, the call filter that logs
  every call, the mapping of `Result` to a tool result, the `Assistant` rate limit and the `FamilyMember` policy.
- **The layer.** A module that offers tools gets a sixth project, `<Module>.Mcp`. It references only its own
  `Application` and `Contracts`, `Identity.Contracts`, `BuildingBlocks.Api` and the SDK. A tool class is a thin
  adapter, like an endpoint: arguments → command or query → `ISender` → tool result. No business rule lives in it.
- **Registration.** `Add<Module>Module` registers its tools. The host has no list of tools; removing a module or its
  `Mcp` reference removes its tools.
- **Placement rule for later AI work.** Inbound (a model calls us): `<Module>.Mcp`. Outbound (we call a model): the
  client in `Infrastructure` behind a port declared in `Application`.
- **No deletes** in the first version; a later delete tool needs its own decision in the spec.

## Consequences

- **Better:** Claude can use the family data with no new service and 0 ₴; each module stays self-contained; the
  agent layer can be checked by tests.
- **Worse / accepted cost:** five more projects; one more package to keep up to date (Dependabot covers it).
- **Follow-up work:** the rules page and the module template in Weretik/obsidian learn the optional `Mcp` layer;
  [ADR-0055](0055-oauth-for-mcp-clients-over-family-sessions.md) decides how clients sign in.

## How it is checked

Architecture tests: `Every_Module_HasAllFiveLayers` (accepts the optional `Mcp`),
`Mcp_Projects_ReferenceOnlyTheirOwnModule`, `McpSdk_IsReferencedOnly_ByMcpProjects_AndBuildingBlocksApi`,
`Every_McpTool_HasADescription_AndASnakeCaseName`, `No_McpTool_Deletes`. Integration tests call the tools through the
SDK's own client against the test server.

## Revisit when

- A module is moved into its own service (its `Mcp` project moves with it, and `/mcp` may need a gateway).
- More than about 30 tools, or tools that need several modules at once (then reconsider a composing layer).
- The application starts calling a model itself (the outbound rule above applies; this record stays).

## History

| Date | Change |
| --- | --- |
| 2026-12-10 | Accepted. |
