# 003 — MCP server: the family data as tools for Claude

- **Service:** `api/`: a new `<Module>.Mcp` project in Expenses, Todos, Gifts, Notes and Shopping; `Identity`, `BuildingBlocks.Api` and the host
- **Architecture source:** [architecture](../../../../architecture/backend.md), [rules](../../../../rules/backend.md),
  [quality targets](../../../../architecture/quality-targets.md)
- **Status:** accepted for delivery
- **Owner:** product owner · **Created:** 2026-12-10 · **Updated:** 2026-12-10
- **Decisions:** [ADR-0054](../../../../adr/0054-mcp-tools-served-by-each-module.md) (where the server and its tools live),
  [ADR-0055](../../../../adr/0055-oauth-for-mcp-clients-over-family-sessions.md) (how Claude signs in)
- **Frontend SDD:** none. The only page is the API's own «connect Claude» sign-in page (stage 3), described here.

The owner wants to talk to Claude about the family data from anywhere: claude.ai in the browser, the phone app,
Claude Desktop and Claude Code. Examples: «додай витрату 340 грн, АТБ, їжа і побут», a photo of a receipt with
«запиши витрату», «додай у справи …», «познач виконаним …», «познач подарунок подарованим», «додай подарунку ціну»,
«запиши факт про Машу», «що подарувати Маші на день народження за 300 грн», «додай у покупки …», «познач куплено».
He also wants home-app to be his practice ground for AI integration. This is its first AI feature, and the Kedr SEO MCP
server will be built the same way later.

Claude reads receipt photos and checks gift prices on the web by itself. The server gives it hands to the data, not
eyes: no OCR or scraping on the server.

Written from the backend SDD template (Weretik/obsidian `Templates/backend-sdd`), condensed to one page per part.

## Delivery in three stages

| Stage | What | How the owner checks it |
| --- | --- | --- |
| 1 | `/mcp` in the API and the six read tools, protected by the existing session Bearer token | MCP Inspector or Claude Code on his computer, with the site's token |
| 2 | The seven write tools | the same |
| 3 | OAuth 2.1 in Identity: metadata, client registration, the «connect Claude» page, the token endpoint | the connector added in claude.ai, then used from the phone |

Each stage is one pull request with its own tests and docs, merged on the owner's approval.

## State

- Specification: accepted
- Implementation: not started
- Verification: not started
- Blockers: none

## Parts

- [Requirements: scope, rules and scenarios](requirements.md)
- [Design: tools, ports, authentication, contract](design.md)
- [Tasks and traceability](tasks.md)

## Change history

- 2026-12-10: first version. The owner chose his own MCP server over one generated from OpenAPI, Claude everywhere
  (remote Streamable HTTP + OAuth), sign-in built on the existing Identity sessions, no deletes in v1, and the tools
  served by each module from its own `<Module>.Mcp` project, a new optional layer «for agents», so that a module carries
  its tools with it («если завтра разбить на микросервисы или отключить модуль, мы просто отключаем в одном месте»).
