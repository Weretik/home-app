# Documentation

All documentation of home-app, for the API and the web app alike, lives in this one folder
([ADR-0052](adr/0052-one-documentation-folder.md)). The code stays in `api/` and `web/`.

| Folder | What it holds |
| --- | --- |
| [architecture/](architecture/) | [backend](architecture/backend.md) and [web](architecture/web.md) architecture, [C4 diagrams](architecture/c4.md), [quality targets](architecture/quality-targets.md), [MCP server plan](architecture/mcp-server-plan.md) |
| [architecture-review/](architecture-review/README.md) | the architecture analysis: the review before, the decisions, the fixes, the review after and the case study |
| [rules/](rules/) | [backend rules](rules/backend.md), [web rules](rules/web.md), [design rules](rules/design.md) |
| [adr/](adr/README.md) | architecture decision records: one numbered series for the API, the web app and the repository, each in the [full template](adr/template.md) |
| [modules/](modules/) | one page per backend module |
| [specs/](specs/README.md) | feature specifications (SDD): [backend](specs/backend/README.md), [web](specs/web/README.md) |
| [contracts/](contracts/openapi.json) | `openapi.json`, generated from the API code on every build |
| [audits/](audits/) | feature code audits |
| [deploy.md](deploy.md) | hosting, secrets, database, scheduler, telemetry |
| [screenshots/](screenshots/) | screenshots for the README |
