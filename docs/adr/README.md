# Architecture decision records

Every architecture decision of home-app, for the API, the web app and the repository, is one record in this folder
([ADR-0053](0053-one-adr-series-in-the-full-template.md)). Records are numbered in the order they were decided; a
changed decision gets a new record that supersedes or amends the old one.

## What gets an ADR

A decision that is hard to reverse, or crosses modules or both halves, or sets a module, an external system, hosting,
security, the data model of the whole system, a way of running work, or a rule CI enforces.

A choice inside one module or one screen is not an ADR. It goes to the «Design decisions» section of its
[module page](../modules/), of the [web architecture](../architecture/web.md) or of the
[design rules](../rules/design.md), in the same shape: context, options, decision, consequences, revisit when.

## How to write one

1. Copy [template.md](template.md) to `NNNN-short-slug.md` with the next free number.
2. Title it `# ADR-NNNN: <the decision as a statement>`.
3. Fill every section: the context with numbers, the drivers tied to the
   [quality targets](../architecture/quality-targets.md), at least two options plus «do nothing», the decision, the
   consequences, the check that keeps the code honest, and when to look again.
4. Add it to the table below in the same pull request. `DocumentationIndexTests` fails otherwise.

Status is one of Proposed, Accepted, Superseded or Deprecated. A record that is partly replaced keeps «Accepted» and
names the record that replaced the part.

## Records

| ADR | Decision | Area | Status | Date |
| --- | --- | --- | --- | --- |
| [ADR-0001](0001-modular-monolith.md) | One deployable API built as a modular monolith, not microservices | backend · structure | Accepted | 2026-11-16 |
| [ADR-0002](0002-module-projects-and-contracts.md) | Five projects per module; other modules are used only through `Contracts` | backend · structure | Accepted (amended) | 2026-11-16 |
| [ADR-0003](0003-result-and-typed-errors.md) | Business rules return `Result` with a typed `Error`; exceptions are for bugs and outages | backend · error handling | Accepted | 2026-11-16 |
| [ADR-0004](0004-dbcontext-port-instead-of-repositories.md) | A `DbContext` port per module instead of repositories | backend · data access | Accepted | 2026-11-16 |
| [ADR-0005](0005-schema-per-module.md) | One PostgreSQL database with a schema per module, no foreign keys across schemas | backend · data | Accepted | 2026-11-16 |
| [ADR-0006](0006-outbox-with-scheduled-tick.md) | Side effects go through an outbox delivered by a scheduled HTTP tick | backend · background work | Accepted | 2026-11-16 |
| [ADR-0007](0007-idempotency-key-for-creates.md) | Creates that must not happen twice take an `Idempotency-Key` | backend · API, data | Accepted | 2026-11-16 |
| [ADR-0008](0008-openapi-generated-from-code.md) | The OpenAPI document is generated from the code and committed | backend · API contract | Accepted | 2026-11-16 |
| [ADR-0009](0009-mediator-pipeline.md) | Source-generated Mediator with logging and validation behaviors | backend · use cases | Accepted | 2026-11-16 |
| [ADR-0010](0010-folder-rules-enforced-by-tests.md) | Folders are named by meaning and hold at most six code files, checked by tests | backend and web · code organisation | Accepted | 2026-11-16 |
| [ADR-0011](0011-rate-limits-on-anonymous-writes.md) | Writes and sign-in are rate limited per client address by the built-in limiter | backend · security | Accepted | 2026-11-17 |
| [ADR-0012](0012-monorepo-on-the-template.md) | One repository with an API half and a web half, built on fullstack-modular-template | repository · structure | Accepted | 2026-11-26 |
| [ADR-0013](0013-azure-free-hosting.md) | Host the API on App Service F1 and the web app on Static Web Apps Free | repository · hosting | Accepted | 2026-11-26 |
| [ADR-0014](0014-postgres-at-hosting-provider.md) | PostgreSQL is a separate database at the hosting provider the owner already pays for | repository · data | Accepted | 2026-11-26 |
| [ADR-0015](0015-sdd-first-feature-delivery.md) | Every feature goes specification (SDD) → implementation → architecture audit → merge | repository · delivery process | Accepted | 2026-11-26 |
| [ADR-0016](0016-expenses-module-model.md) | One Expenses module owns expenses and incomes, with categories as data | backend · Expenses module, data | Accepted | 2026-11-26 |
| [ADR-0017](0017-expenses-open-until-identity.md) | Expenses stay readable and editable without sign-in until the Identity module exists | backend · security (temporary) | Superseded by [ADR-0037](0037-google-sign-in-with-server-sessions.md) on 2026-11-27 | 2026-11-26 |
| [ADR-0018](0018-migrations-as-bundles-in-deploy.md) | Production migrations run as EF Core bundles in the deploy job, before the new version starts | backend · data, delivery | Accepted | 2026-11-26 |
| [ADR-0019](0019-row-version-via-xmin-for-edits.md) | Edits are guarded by a row version taken from PostgreSQL `xmin` | backend · data, concurrency | Accepted | 2026-11-26 |
| [ADR-0020](0020-gifts-module-model.md) | Gift ideas get their own Gifts module with a `Gift` aggregate | backend · Gifts module | Accepted | 2026-11-26 |
| [ADR-0021](0021-every-rule-checked-by-a-test.md) | Every architecture rule, backend and web, has an automated check or a written reason why it is review only | repository · rules, CI | Accepted | 2026-11-26 |
| [ADR-0022](0022-todos-module-model.md) | To-dos get their own Todos module; steps live inside the task, categories are data | backend · Todos module | Accepted | 2026-11-26 |
| [ADR-0023](0023-shopping-module-model.md) | The Shopping module keeps one item table; list, cart and history are computed on read | backend · Shopping module | Accepted | 2026-11-26 |
| [ADR-0024](0024-notifications-module-and-telegram-webhook.md) | One family Telegram bot in a Notifications module, with a webhook and digests through the outbox | backend · Notifications module, integration | Accepted | 2026-11-26 |
| [ADR-0025](0025-scheduler-github-actions-cron.md) | A GitHub Actions cron calls the ticks every 15 minutes | backend · background work, delivery | Accepted (amended) | 2026-11-26 |
| [ADR-0026](0026-integration-events-through-the-outbox.md) | Modules tell each other about changes through integration events in the outbox | backend · module communication | Accepted | 2026-11-26 |
| [ADR-0027](0027-single-vite-app-without-nx.md) | The web app is one Vite React app, without an Nx workspace | web · structure, tooling | Accepted | 2026-11-26 |
| [ADR-0028](0028-react-spa-mui-react-query.md) | A React single-page app with Material UI and TanStack Query, never indexed | web · framework, state | Accepted | 2026-11-26 |
| [ADR-0029](0029-typed-client-from-openapi.md) | The web app calls the API only through a typed client generated from the contract | web · API access | Accepted | 2026-11-26 |
| [ADR-0030](0030-feature-folders-checked-in-ci.md) | Feature folders with boundaries checked in CI by our own script | web · structure | Accepted | 2026-11-26 |
| [ADR-0031](0031-section-pages-as-tabs-with-state-in-the-url.md) | A section's pages are tabs, and the month and filters live in the URL | web · navigation, state | Accepted | 2026-11-26 |
| [ADR-0032](0032-editing-in-dialogs-with-idempotency-and-versions.md) | Editing happens in dialogs, with an `Idempotency-Key`, `If-Match` versions and signed colours | web · forms, writes | Accepted (amended) | 2026-11-26 |
| [ADR-0033](0033-writes-refresh-their-backend-module.md) | A write refreshes every query of its backend module | web · server state | Accepted | 2026-11-26 |
| [ADR-0034](0034-live-shared-list-with-optimistic-ticks-and-polling.md) | The shopping list is live through optimistic ticks and 20-second polling | web · Shopping section, server state | Accepted (part superseded) | 2026-11-26 |
| [ADR-0035](0035-post-deploy-smoke-reads-every-section.md) | Tests use real-format secrets, outside clients run for real, and the deploy reads every section | repository · testing, delivery | Accepted (amended) | 2026-11-27 |
| [ADR-0036](0036-conventional-branch-names.md) | Branch names, commits and pull request titles follow Conventional Branch and Conventional Commits, checked in CI | repository · git process | Accepted | 2026-11-27 |
| [ADR-0037](0037-google-sign-in-with-server-sessions.md) | Google sign-in for the family, server-side sessions, every endpoint closed by default | backend · Identity module, security | Accepted (amended) | 2026-11-27 |
| [ADR-0038](0038-ukrainian-user-facing-texts.md) | Everything people read is Ukrainian, kept in place without an i18n library | backend + web · language | Accepted | 2026-11-27 |
| [ADR-0039](0039-allowlist-position-says-who-the-member-is.md) | The position on the allowlist says which family member signed in | backend · Identity module | Accepted | 2026-11-27 |
| [ADR-0040](0040-notes-module-model.md) | Notes about each other get their own Notes module; one note is one statement | backend · Notes module | Accepted | 2026-11-27 |
| [ADR-0041](0041-current-member-through-identity-contracts.md) | Other modules learn who is signed in only through `Identity.Contracts` | backend · module boundaries, security | Accepted | 2026-11-27 |
| [ADR-0042](0042-web-push-next-to-telegram.md) | Web Push with VAPID next to Telegram, sent by the API itself | backend · Notifications module, integration | Accepted | 2026-11-27 |
| [ADR-0043](0043-external-cron-and-scheduler-heartbeat.md) | cron-job.org calls the ticks, the GitHub cron is the backup, and the API keeps a heartbeat | backend · background work, operations | Accepted | 2026-11-27 |
| [ADR-0044](0044-telemetry-in-application-insights.md) | Telemetry goes to Application Insights through OpenTelemetry; alerts stay free | backend · observability | Accepted | 2026-11-27 |
| [ADR-0045](0045-separate-deploy-check-key.md) | The deploy check reads with its own key; the scheduler key only runs the ticks | backend · security | Accepted | 2026-11-27 |
| [ADR-0046](0046-sign-in-gate-with-google-button-and-bearer-token.md) | A sign-in gate with the Google button, and the session token as a bearer header from `localStorage` | web · sign-in, security | Accepted | 2026-11-27 |
| [ADR-0047](0047-service-worker-with-update-prompt.md) | A service worker precaches the app and waits for «Оновити» | web · PWA, offline, push | Accepted | 2026-11-27 |
| [ADR-0048](0048-offline-cache-and-queued-writes.md) | The query cache is kept in IndexedDB; a few writes wait for the network | web · offline, data | Accepted (amended) | 2026-11-27 |
| [ADR-0049](0049-session-max-age-and-sign-out-everywhere.md) | A session ends 90 days after sign-in at the latest; a member can sign out everywhere | backend + web · Identity, security | Accepted | 2026-11-28 |
| [ADR-0050](0050-typed-ids-for-every-entity.md) | Every entity has its own typed id | backend · Domain, all modules | Accepted | 2026-11-28 |
| [ADR-0051](0051-value-objects-and-checked-aggregate-roots.md) | Value objects are record structs, aggregate roots are checked | backend · Domain, all modules | Accepted | 2026-11-28 |
| [ADR-0052](0052-one-documentation-folder.md) | All documentation in one root folder | repository · documentation | Accepted (amended) | 2026-11-30 |
| [ADR-0053](0053-one-adr-series-in-the-full-template.md) | One ADR series in `docs/adr/` for architecture decisions only, every record in the full template | repository · documentation | Accepted | 2026-12-01 |
| [ADR-0054](0054-mcp-tools-served-by-each-module.md) | The API serves MCP at `/mcp`; each module brings its tools in an optional `<Module>.Mcp` project | backend · structure, AI integration | Accepted | 2026-12-10 |
| [ADR-0055](0055-oauth-for-mcp-clients-over-family-sessions.md) | Identity is the OAuth 2.1 server for MCP clients; a client's token is a family session | backend · Identity, security | Accepted | 2026-12-10 |
