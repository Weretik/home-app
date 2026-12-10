# MCP server — design

Decisions: [ADR-0054](../../../../adr/0054-mcp-tools-served-by-each-module.md) (the `<Module>.Mcp` layer),
[ADR-0055](../../../../adr/0055-oauth-for-mcp-clients-over-family-sessions.md) (OAuth over family sessions).
Package: the official C# SDK `ModelContextProtocol.AspNetCore` (Microsoft and Anthropic), version pinned in
`api/Directory.Packages.props`.

## Where the code lives

```
api/src/
  BuildingBlocks/BuildingBlocks.Api/Mcp/
    McpRegistration.cs        AddFamilyMcp(): AddMcpServer().WithHttpTransport(stateless) + the call filter
    McpToolCallLog.cs         the call-tool filter: one mcp.tool_call log line per call (R-012)
    McpToolResults.cs         Result → CallToolResult (isError, Ukrainian message, error code) (R-005)
  Host/Host.Api/Program.cs    builder.Services.AddFamilyMcp(); app.MapFamilyMcp()   (composition only)
  Modules/Todos/
    Todos.Mcp/                ← new optional sixth project of a module
      TodoReadTools.cs        find_todos
      TodoWriteTools.cs       add_todo, complete_todo
      TodosMcpRegistration.cs services.AddMcpServer().WithTools<TodoReadTools>().WithTools<TodoWriteTools>()
    Todos.Api/TodosModule.cs  AddTodosModule() also calls AddTodosMcp()
  Modules/Expenses/Expenses.Mcp/, Gifts.Mcp/, Notes.Mcp/, Shopping.Mcp/   the same shape
```

- `<Module>.Mcp` references its own `Application` and `Contracts`, `Identity.Contracts` (for `ICurrentMember`),
  `BuildingBlocks.Api` and the SDK. Nothing else. `<Module>.Api` references `<Module>.Mcp` only to register it.
- Identity and Notifications have no tools and no `Mcp` project.
- A tool class is a thin adapter like an endpoint: it maps arguments to a command or query, sends it through
  `ISender`, and maps the `Result` to the tool result. No business rule lives in a tool.
- The SDK registers each tool as a DI service, so a module adding its own tools needs no list in the host. Removing a
  module (or its `Mcp` reference) removes its tools (R-014).

## Endpoint

```csharp
app.MapMcp("/mcp")
   .RequireAuthorization(IdentityPolicies.FamilyMember)   // new policy: the Session scheme only, no deploy check key (R-001)
   .RequireRateLimiting(RateLimitPolicies.Assistant);       // new policy, 60 a minute (R-011)
```

- Transport: Streamable HTTP, `HttpServerSessionMode.Stateless`. The server never calls the client back (no sampling,
  no elicitation), so no session state is kept and any instance can answer.
- The `/mcp` endpoint is excluded from the OpenAPI document: its contract is the MCP protocol and `tools/list`, not REST.
  `EndpointRulesTests` and `AuthorizationRulesTests` get it in their allow-lists with this reason.
- Challenge: `/mcp` authenticates with the existing session scheme and challenges with the SDK's MCP scheme, which
  writes `WWW-Authenticate: Bearer resource_metadata="https://<api>/.well-known/oauth-protected-resource"`.

## Tools

Names are `snake_case` verbs. Each method and parameter has a `[Description]` written for the model: what it does,
when to use it, which tool gives the ids it needs. Results are small records serialized by the SDK as JSON.

| Tool | Parameters | Returns |
| --- | --- | --- |
| `get_month_summary` | `year?`, `month?` (default: the current Kyiv month) | totals spent, earned, saved; per limit: name, limit, spent, left |
| `list_expense_categories` | — | `id`, `name` of every category |
| `add_money_entry` | `kind` (`expense`/`income`), `amount`, `categoryId` (expense), `date?` (default today, Kyiv), `paidBy?` (`me`/`partner`/`shared`, default `me`), `paymentMethod?` (default card), `comment?`, `outsideLimits?` | `id`, a one-line Ukrainian confirmation |
| `find_todos` | `text?`, `assignee?` (`me`/`partner`/`shared`), `dueTo?` | up to 50 active tasks: `id`, `version`, title, assignee, status, due date, category |
| `add_todo` | `title`, `assignee` (default `me`), `dueDate?`, `priority?`, `notes?`, `steps?` | `id`, confirmation |
| `complete_todo` | `id`, `version` | confirmation; `todos.changed_meanwhile` if stale |
| `find_gifts` | `recipient?`, `text?`, `maxPrice?`, `archived?` (default false) | up to 50 gifts: `id`, `version`, name, recipient, price, link, occasion and date, status |
| `update_gift` | `id`, `version`, `price?`, `link?`, `status?` (`gifted`/`dropped`/`wanted`), `giftedOn?` | confirmation |
| `get_notes` | `about?` (`me`/`partner`), `kind?`, `text?` | up to 50 notes: kind, title, details, place, category, important |
| `add_note` | `about` (`me`/`partner`), `kind`, `title`, `details?`, `place?`, `important?` | `id`, confirmation |
| `get_shopping_list` | — | needed items by department: `id`, name, quantity, urgent; the cart count |
| `add_to_shopping` | `text` («молоко, хліб, яйця 10»), `urgent?` | the added items with their departments |
| `mark_bought` | `ids` (1–20) | the items marked bought |

- **`me` / `partner`, not names.** The tool maps `me` to the signed-in member's person through `ICurrentMember` and
  `partner` to the other one. The model never has to know which e-mail is whose, and a request cannot pretend to be the
  other member (R-002).
- **`find_gifts` filters in memory.** `ListGiftsQuery` returns the whole list (a few hundred rows at most); the tool
  filters by recipient, words and price and cuts to 50 (R-010). No new query.
- **`update_gift` gets one new use case**, `Gifts.Application/Features/Items/Commands/SetGiftPrice`
  (`SetGiftPriceCommand(Id, Version, Price, Link)`), because `UpdateGiftCommand` replaces every field and the variants,
  and a tool must not resend fields it did not read. The status part uses the existing `ChangeGiftStatusCommand`; when
  both are given, the price goes first and the status second with the new version.
- **`complete_todo`** sends `ChangeTodoTaskStatusCommand(Id, Version, Done)`: the same path as the site, so a gift's
  purchase to-do still closes its gift.
- **`mark_bought` gets one new use case**, `Shopping.Application/Features/Items/Commands/SetItemsStatus`
  (`SetItemsStatusCommand(Ids, Status, By)`): one query for the items, one save, a target value per item. Sending
  `SetItemStatusCommand` once per id would be a save in a loop, which the database rules forbid.

## Errors and repeats

- `McpToolResults.From(Result)`: success → the tool's record; a business error → `CallToolResult { IsError = true }`
  with text `«<Ukrainian message>» (<code>)`. Unexpected exceptions are turned into a generic error by the SDK, which
  hides the details unless the exception is an `McpException` (R-005).
- Creates generate a new `Idempotency-Key` per call (R-009). A tool call is not retried by the transport in the
  stateless mode, and the model calling the same tool twice is a different intent as far as the server can tell. The
  log line and the site's delete are the remedy; a duplicate is cheap to fix and has not been seen in the bot or the
  site.

## Log line (R-012)

The SDK call-tool filter in `BuildingBlocks.Api/Mcp` wraps every call:

```
mcp.tool_call tool=add_money_entry person=Vitaliy client=claude outcome=ok duration_ms=38
```

It reaches Application Insights through the existing telemetry ([ADR-0044](../../../../adr/0044-telemetry-in-application-insights.md)).
The client name comes from the session (stage 3) or `unknown` (stage 1, a site token).

## Authentication (stage 3, ADR-0055)

Identity becomes a small OAuth 2.1 authorization server. Everything sits in `Identity.*` next to the existing sign-in.

```mermaid
sequenceDiagram
    participant C as Claude
    participant A as API (/mcp, Identity)
    participant G as Google
    participant M as Member's browser
    C->>A: POST /mcp (no token)
    A-->>C: 401 WWW-Authenticate resource_metadata
    C->>A: GET /.well-known/oauth-protected-resource, /.well-known/oauth-authorization-server
    C->>A: POST /oauth/register (redirect_uris)
    A-->>C: client_id
    C->>M: open /oauth/authorize?client_id&redirect_uri&code_challenge&state
    M->>A: GET /oauth/authorize → page «Підключити Claude до Дому»
    M->>G: Google button
    G-->>M: ID token
    M->>A: POST /oauth/authorize/complete (ID token + the request)
    A-->>M: redirect to Claude with code
    C->>A: POST /oauth/token (code + code_verifier)
    A-->>C: access_token = a new family session
    C->>A: POST /mcp (Bearer)
```

| Endpoint | Anonymous | Rate limit | Notes |
| --- | --- | --- | --- |
| `GET /.well-known/oauth-protected-resource` | yes | — | served by the SDK's MCP authentication scheme |
| `GET /.well-known/oauth-authorization-server` | yes | — | static document from settings |
| `POST /oauth/register` | yes | `SignIn` | public clients, redirect hosts from `Identity:OAuth:RedirectHosts` |
| `GET /oauth/authorize` | yes | — | validates, then the page (static HTML + the Google script, CSP header) |
| `POST /oauth/authorize/complete` | yes | `SignIn` | Google ID token check + allowlist, returns the redirect URL with the code |
| `POST /oauth/token` | yes | `SignIn` | form-encoded, `authorization_code` + PKCE S256 |

All are excluded from the OpenAPI document (protocol endpoints) and added to the anonymous list in
`AuthorizationRulesTests` with the reason.

### Data (schema `identity`)

| Table | Columns |
| --- | --- |
| `oauth_clients` | `id uuid pk` (the `client_id`), `name varchar(200)`, `redirect_uris text[]`, `created_at_utc`. At most 50 rows; registration past that answers `400`. |
| `oauth_codes` | `code_hash char(64) pk`, `client_id uuid`, `redirect_uri varchar(2048)`, `code_challenge varchar(128)`, `email varchar(320)`, `name`, `picture_url`, `expires_at_utc`, `used_at_utc null`. Codes older than a day are deleted at the next authorize. |
| `sessions` (existing) | new nullable `client_name varchar(200)`: `null` for the site, the client's name for an MCP client. |

The migration only adds tables and a nullable column, so the previous release keeps working
([ADR-0018](../../../../adr/0018-migrations-as-bundles-in-deploy.md)).

### Settings and manual steps

- `Identity:OAuth:RedirectHosts:0..n` (`claude.ai`, `claude.com`, `localhost`, `127.0.0.1`) and `Identity:OAuth:Issuer`
  (the public API origin). Not secret.
- The Google OAuth client gets the API origin in «Authorized JavaScript origins», because the page with the button is
  served by the API. A manual step for the owner in Google Cloud Console, listed in [deployment](../../../../deploy.md).

## Threats (short)

| Threat | Answer |
| --- | --- |
| A stranger finds `/mcp` | `401` without a session; the allowlist decides who gets one (R-001, R-023). |
| A malicious app registers itself and phishes a member | redirect hosts are an allowlist; the page names the client and asks to confirm. |
| A code is stolen on its way back | PKCE S256, 5 minutes, one use (R-024). |
| A token leaks from a client | it is a session: 90 days at most, «sign out everywhere» ends it (R-025, R-026). |
| Prompt injection: a note or a web page tells Claude «delete everything» | no delete tools (R-004); every change is one small, logged, reversible step on the site (R-012). |
| The model sends someone else's identity | ignored: the acting member comes from the session (R-002). |
