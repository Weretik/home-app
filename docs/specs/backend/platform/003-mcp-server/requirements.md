# MCP server — scope, rules and scenarios

## Goal

As either member, I want to tell Claude what happened («витрата 340 грн, АТБ», «купили молоко», «Маша не любить
томатний сік») from my phone or computer, so that the family data stays current without opening the site, and to ask
Claude questions over that data («що подарувати Маші за 300 грн?»).

## In scope

- One MCP endpoint, `/mcp`, in the existing API: Streamable HTTP transport, stateless.
- Thirteen tools over five modules (table below). Six only read, seven add or change.
- Sign-in for MCP clients through OAuth 2.1 with the family's Google accounts (stage 3).
- A log line for every tool call: who, which tool, the outcome, the duration.

## Out of scope

- Deletes. The owner wants them later, not in v1: a misunderstood «прибери молоко» must mark the item bought, not erase
  it.
- Resources and prompts (the other two MCP capabilities). Tools are enough for the scenarios.
- A model inside the API. The model is the user's own Claude, paid by the user's subscription. The API calls no AI
  provider.
- OCR of receipts and price scraping: Claude does both itself before it calls a tool.
- A server on the user's computer (stdio). It would not reach claude.ai or the phone.
- Telegram, the budget settings, the savings jar, steps of to-dos, gift variants and details, note categories, shop
  departments and keywords: they stay on the site.

## Actors

- Member A, member B: sign in to Claude's connector with their Google account (the same allowlist as the site). Each one
  sees their own name as the author of what Claude adds for them.
- MCP clients: claude.ai (browser and phone), Claude Desktop, Claude Code, MCP Inspector. A client acts only for the
  member who connected it.

## Tools

| Tool | Module | Kind | Built on |
| --- | --- | --- | --- |
| `get_month_summary` | Expenses | read | `GetMonthSummaryQuery` |
| `list_expense_categories` | Expenses | read | `ListCategoriesQuery` |
| `add_money_entry` | Expenses | write | `CreateExpenseCommand`, `CreateIncomeCommand` |
| `find_todos` | Todos | read | `ListTodoTasksQuery` |
| `add_todo` | Todos | write | `CreateTodoTaskCommand` |
| `complete_todo` | Todos | write | `ChangeTodoTaskStatusCommand` |
| `find_gifts` | Gifts | read | `ListGiftsQuery` |
| `update_gift` | Gifts | write | new `SetGiftPriceCommand`, `ChangeGiftStatusCommand` |
| `get_notes` | Notes | read | `ListNotesQuery` |
| `add_note` | Notes | write | `CreateNoteCommand` |
| `get_shopping_list` | Shopping | read | `ListItemsQuery` |
| `add_to_shopping` | Shopping | write | `AddItemsCommand` (the same text parsing as the site's quick add) |
| `mark_bought` | Shopping | write | new `SetItemsStatusCommand` (one save for several items) |

## Business rules

| ID | Rule |
| --- | --- |
| R-001 | `/mcp` answers only a signed-in family member. Without a valid session it answers `401` with `WWW-Authenticate: Bearer resource_metadata="…"` (RFC 9728). The deploy check key cannot call it. |
| R-002 | Who acts is taken from the session (`ICurrentMember`), never from tool arguments. Payer, income person, `AddedBy`, note author and the shopping `By` default to the signed-in member. A tool may name the *other* member only where the site lets a member do the same (a to-do for Maria, a note about Vitaliy, an expense paid by the partner). |
| R-003 | A tool changes data only through its module's existing use case, so the same validators, `Result` errors, row versions and idempotency apply as on the site. A tool never touches a `DbContext`. |
| R-004 | No tool deletes anything. No tool name starts with `delete`, `remove` or `clear`. |
| R-005 | A business error comes back to Claude as a tool error (`isError: true`) with the module's Ukrainian message and its code, for example `todos.changed_meanwhile`. An unexpected exception comes back as a generic error with no internals. |
| R-006 | Every change tool has a find tool that returns the ids it needs («find, then change»). Ids are never guessed. |
| R-007 | `complete_todo`, `mark_bought` and the status part of `update_gift` set a target value: repeating the call changes nothing. |
| R-008 | `update_gift` takes the version from `find_gifts`. A stale version answers `gifts.changed_meanwhile`, and Claude must call `find_gifts` again. `complete_todo` takes the version from `find_todos` in the same way. |
| R-009 | Each create sends a fresh `Idempotency-Key`. A repeat inside the same request (a transport retry) is caught by the module; a second identical call by the model creates a second entry, which the log shows and the site can delete (accepted, see design). |
| R-010 | Read tools return compact results for the model: at most 50 rows, only the fields a decision needs, amounts in hryvnias, dates as ISO dates. A cut list says so and how to narrow it. |
| R-011 | `/mcp` has its own rate limit policy, `Assistant`: 60 calls a minute per client address. Every write inside a tool still counts as one call, not as a `PublicWrite`. |
| R-012 | Each tool call writes one structured log line (`mcp.tool_call`): the member's person, the client (`claude`, `inspector`, …), the tool, the outcome (`ok` or the error code) and the duration. No arguments and no results are logged. |
| R-013 | Tool and parameter descriptions are in English (for the model); every text a tool returns to the user is Ukrainian, as on the site ([ADR-0038](../../../../adr/0038-ukrainian-user-facing-texts.md)). |
| R-014 | The tools of a module live in that module's `<Module>.Mcp` project and are registered by the module (`Add<Module>Module`). Removing a module, or its `Mcp` project, removes its tools; no other code changes. |

### OAuth (stage 3)

| ID | Rule |
| --- | --- |
| R-020 | `/.well-known/oauth-protected-resource` describes `/mcp` and names the API itself as the authorization server. `/.well-known/oauth-authorization-server` lists the endpoints below, `S256` only, `authorization_code` only, public clients only. |
| R-021 | `POST /oauth/register` (dynamic client registration, RFC 7591) accepts a public client (`token_endpoint_auth_method: none`) whose every redirect URI is on the allowlist `Identity:OAuth:RedirectHosts` (`claude.ai`, `claude.com`, and `localhost` / `127.0.0.1` for desktop tools). Anything else answers `400 invalid_redirect_uri`. Rate limit `SignIn`. |
| R-022 | `GET /oauth/authorize` checks the client, the exact redirect URI, `response_type=code`, `code_challenge_method=S256` and `state`, then shows the «Підключити Claude до Дому» page with the Google button. A bad client or redirect URI shows an error page and never redirects. |
| R-023 | After a Google sign-in on that page the API checks the ID token and the e-mail allowlist exactly as `POST /api/identity/sign-in` does, then redirects to the client with a one-time code. A refused e-mail redirects with `error=access_denied`. |
| R-024 | A code is random, stored only as a hash, valid 5 minutes, bound to the client, the redirect URI, the PKCE challenge and the member, and works once. |
| R-025 | `POST /oauth/token` exchanges a valid code and its `code_verifier` for an access token that *is* a family session: the same hashing, 30-day slide and 90-day cap ([ADR-0049](../../../../adr/0049-session-max-age-and-sign-out-everywhere.md)), marked with the client's name. No refresh token in v1: after the session ends the client signs in again. Rate limit `SignIn`. |
| R-026 | «Вийти на всіх пристроях» on the site also ends every Claude session of that member. |

## Acceptance scenarios

| ID | Scenario |
| --- | --- |
| SC-001 | Without a token, `tools/list` answers `401` with `resource_metadata`; with member B's session it lists 13 tools (6 after stage 1). |
| SC-002 | «Скільки ми витратили цього місяця і скільки лишилось на їжу?» → `get_month_summary` returns the same figures as the site's «Сводка». |
| SC-003 | A receipt photo with «запиши витрату, їжа і побут» → `list_expense_categories`, then `add_money_entry` (expense, 340, the category id, payer = the signed-in member). The expense shows on the site with the right payer. |
| SC-004 | «Додай Маші справу купити лампочки» → `add_todo` with assignee Maria; the author is the signed-in member. «Познач виконаним лампочки» → `find_todos` («лампочки»), then `complete_todo`; calling it again changes nothing. |
| SC-005 | «Подарунок навушники для Віталія тепер коштує 1200» → `find_gifts`, then `update_gift` with the price. If the gift was edited on the site meanwhile, the tool answers `gifts.changed_meanwhile`, and after a new `find_gifts` the update succeeds. |
| SC-006 | «Що подарувати Маші на день народження за 300 грн?» → `find_gifts` (recipient Maria, price up to 300) and `get_notes` (about Maria, likes); Claude answers from both and changes nothing. |
| SC-007 | «Додай молоко, хліб і яйця 10» → `add_to_shopping`, the items land in their departments as with the site's quick add. «Купили молоко» → `get_shopping_list`, then `mark_bought`. |
| SC-008 | «Запиши, що Маша не любить молоко з АТБ» → `add_note` (about Maria, dislikes, title «Молоко», place «АТБ»); the author is the signed-in member. |
| SC-009 | No tool can delete: `tools/list` has no delete tool, and Claude says it cannot delete when asked. |
| SC-010 | (stage 3) In claude.ai: Settings → Connectors → add `https://<api>/mcp` → the «Підключити Claude» page → Google → back in Claude, the tools work. A third Google account is refused. The phone app shows the same connector. |
| SC-011 | (stage 3) «Вийти на всіх пристроях» on the site, then a tool call from Claude answers `401`. |

## Non-functional requirements

| Requirement | Value | Check |
| --- | --- | --- |
| Speed | a tool call within PERF1 (P95 ≤ 0.4 s on a warm server); the model's own time is not ours | telemetry, `mcp.tool_call` duration |
| Cost | 0 ₴: the same App Service, no AI provider, no new service (COST1) | Azure bill |
| Security | SEC1 holds for `/mcp`; a Claude token is limited like any session (SEC2); no outside key gets family data (SEC3) | authorization and integration tests |
| Ease of change | a new tool is one method in the module's `Mcp/` folder plus a test (MOD1) | the next tool added |
