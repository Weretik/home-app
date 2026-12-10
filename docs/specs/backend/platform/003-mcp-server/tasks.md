# MCP server — tasks and traceability

Every behaviour task follows the cycle of the template: smallest focused test → red → minimal code → green →
refactor → affected regression run. Evidence is the CI run of the pull request.

## Stage 1 — `/mcp` and the read tools

| ID | Responsibility | Paths | Test level | Covers |
| --- | --- | --- | --- | --- |
| EN-001 | The rule change of ADR-0054: optional `<Module>.Mcp` project; `Every_Module_HasAllFiveLayers` accepts it; new tests `Mcp_Projects_ReferenceOnlyTheirOwnModule`, `McpSdk_IsReferencedOnly_ByMcpProjects_AndBuildingBlocksApi`, `Every_McpTool_HasADescription_AndASnakeCaseName`, `No_McpTool_Deletes` | `api/tests/ArchitectureTests/Boundaries/`, `docs/rules/backend.md` | architecture | R-003, R-004, R-014 |
| EN-002 | Package `ModelContextProtocol.AspNetCore` in `Directory.Packages.props`; `BuildingBlocks.Api/Mcp/` (`AddFamilyMcp`, `MapFamilyMcp`, the call filter, `McpToolResults`); `Assistant` rate limit policy; `FamilyMember` authorization policy; host wiring | `BuildingBlocks.Api`, `Identity.Api`, `Host.Api` | unit + integration | R-001, R-005, R-011, R-012 |
| TS-001 | `Expenses.Mcp`: `get_month_summary`, `list_expense_categories` | `Expenses.Mcp/` | integration (SDK client over the test server) | SC-002 |
| TS-002 | `Todos.Mcp`: `find_todos` | `Todos.Mcp/` | integration | R-010 |
| TS-003 | `Gifts.Mcp`: `find_gifts` (in-memory filter, cut to 50) | `Gifts.Mcp/` | unit (filter) + integration | R-010, SC-006 |
| TS-004 | `Notes.Mcp`: `get_notes` | `Notes.Mcp/` | integration | SC-006 |
| TS-005 | `Shopping.Mcp`: `get_shopping_list` | `Shopping.Mcp/` | integration | — |
| TS-006 | Access: `401` with `resource_metadata` without a session, `401` with the deploy check key, `tools/list` with a session | `IntegrationTests/Api/Mcp/` | integration | R-001, SC-001 |
| TS-007 | Docs: module pages (tools section), backend architecture, C4, rules, README and AGENTS.md, «how to connect with a site token» in the deploy guide | `docs/` | review | — |

## Stage 2 — the write tools

| ID | Responsibility | Paths | Test level | Covers |
| --- | --- | --- | --- | --- |
| TS-010 | `add_money_entry` (expense and income, `me`/`partner`/`shared`, defaults) | `Expenses.Mcp/` | unit (mapping) + integration | R-002, R-009, SC-003 |
| TS-011 | `add_todo`, `complete_todo` (version, repeat changes nothing, a gift's to-do closes the gift) | `Todos.Mcp/` | integration | R-007, R-008, SC-004 |
| TS-012 | `SetGiftPrice` use case (command, validator, handler, version check) | `Gifts.Application/Features/Items/Commands/SetGiftPrice/` | unit + integration | R-008 |
| TS-013 | `update_gift` (price, link, status; price first, then status) | `Gifts.Mcp/` | integration | SC-005 |
| TS-014 | `add_note` (author from the session, `about` = `me`/`partner`) | `Notes.Mcp/` | integration | R-002, SC-008 |
| TS-015 | `SetItemsStatus` use case (one query, one save, up to 20 ids) | `Shopping.Application/Features/Items/Commands/SetItemsStatus/` | unit + integration | — |
| TS-016 | `add_to_shopping`, `mark_bought` | `Shopping.Mcp/` | integration | R-007, SC-007 |
| TS-017 | Business errors come back as tool errors with the Ukrainian message and the code | `IntegrationTests/Api/Mcp/` | integration | R-005 |
| TS-018 | Docs: module pages, feature lists | `docs/` | review | — |

## Stage 3 — OAuth for MCP clients

| ID | Responsibility | Paths | Test level | Covers |
| --- | --- | --- | --- | --- |
| TS-020 | Domain: `OAuthClient`, `AuthorizationCode` (hash, expiry, one use, PKCE check), `Session.ClientName` | `Identity.Domain/` | unit | R-024, R-025 |
| TS-021 | Persistence: tables, configurations, migration, bundle in the deploy workflow | `Identity.Infrastructure/` | integration | — |
| TS-022 | Metadata: protected resource (SDK scheme) and authorization server documents | `Identity.Api/` | integration | R-020 |
| TS-023 | `POST /oauth/register` with the redirect host allowlist and the 50-client cap | `Identity.Application/Features/OAuth/` + endpoint | unit (validator) + integration | R-021 |
| TS-024 | `GET /oauth/authorize` (checks, page, error page) and `POST /oauth/authorize/complete` (Google, allowlist, code) | same | integration | R-022, R-023 |
| TS-025 | `POST /oauth/token` (code + verifier → session with the client name; reuse and expiry refused) | same | unit + integration | R-024, R-025 |
| TS-026 | «Sign out everywhere» ends Claude sessions too | `IntegrationTests/Api/Identity/` | integration | R-026, SC-011 |
| TS-027 | Manual: the connector in claude.ai and on the phone; a third account refused | — | manual | SC-010 |
| TS-028 | Docs: Identity page, ADR-0055 status, deploy guide (Google origin, settings), threat table | `docs/` | review | — |

## Readiness

- [x] Rules and scenarios have ids and are testable.
- [x] Every tool is mapped to an existing use case; two new use cases named (`SetGiftPrice`, `SetItemsStatus`).
- [x] Rate limit decided for `/mcp` and every OAuth endpoint.
- [x] Idempotency decided per write tool (R-007, R-009).
- [x] Schema change known (stage 3 only), additive, the previous release keeps working.
- [x] Out of scope written down (deletes, resources, prompts, a model inside the API, OCR).

## Delivery readiness (filled before each merge)

- [ ] Stage 1: unit, architecture, integration tests green; checked with MCP Inspector.
- [ ] Stage 2: the same; every scenario SC-002…SC-009 tried from Claude Code.
- [ ] Stage 3: the same; SC-010 and SC-011 done by the owner.
- [ ] Backend code audit and AI feature review (obsidian `ai-feature-review`) after stage 3, findings fixed or recorded.
