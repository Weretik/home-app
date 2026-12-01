# Architecture decision records

Every lasting decision of home-app, for the API, the web app and the repository, is one record in this folder
([ADR-0080](0080-one-adr-series-in-the-full-template.md)). Records are numbered in the order they were decided and
never renumbered again; a changed decision gets a new record that supersedes or amends the old one.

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
| [ADR-0002](0002-module-projects-and-contracts.md) | Five projects per module; other modules are used only through `Contracts` | backend · structure | Accepted | 2026-11-16 |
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
| [ADR-0017](0017-one-time-sheet-import.md) | The Google Sheet is imported once through a keyed, idempotent command | backend · Expenses module, data migration | Accepted | 2026-11-26 |
| [ADR-0018](0018-expenses-open-until-identity.md) | Expenses stay readable and editable without sign-in until the Identity module exists | backend · security (temporary) | Superseded by [ADR-0057](0057-google-sign-in-with-server-sessions.md) on 2026-11-27 | 2026-11-26 |
| [ADR-0019](0019-migrations-as-bundles-in-deploy.md) | Production migrations run as EF Core bundles in the deploy job, before the new version starts | backend · data, delivery | Accepted | 2026-11-26 |
| [ADR-0020](0020-row-version-via-xmin-for-edits.md) | Edits are guarded by a row version taken from PostgreSQL `xmin` | backend · data, concurrency | Accepted | 2026-11-26 |
| [ADR-0021](0021-savings-jar-as-signed-movements.md) | The savings jar is a log of signed movements; the balance is never stored | backend · Expenses module, data | Accepted | 2026-11-26 |
| [ADR-0022](0022-spending-limits-as-category-sets.md) | Spending limits are named, overlapping sets of categories stored in the module | backend · Expenses module, data | Accepted (part superseded) | 2026-11-26 |
| [ADR-0023](0023-month-summary-computed-on-read.md) | The month summary is computed on every read; no totals are stored | backend · Expenses module, reads | Accepted | 2026-11-26 |
| [ADR-0024](0024-gifts-module-model.md) | Gift ideas get their own Gifts module with a `Gift` aggregate | backend · Gifts module | Accepted | 2026-11-26 |
| [ADR-0025](0025-gift-variants-owned-by-gift.md) | Gift variants are part of the gift and are replaced as a whole on each edit | backend · Gifts module, data | Accepted | 2026-11-26 |
| [ADR-0026](0026-gifted-gifts-move-to-archive.md) | A gifted or dropped gift moves to an archive by its status | backend · Gifts module | Accepted | 2026-11-26 |
| [ADR-0027](0027-gift-categories-as-editable-data.md) | Gift categories are editable data with a seeded start | backend · Gifts module, data | Accepted | 2026-11-26 |
| [ADR-0028](0028-gift-details-as-reference-data.md) | Personal details are reference data of the Gifts module, shown read-only on the home page | backend · Gifts module, personal data | Accepted | 2026-11-26 |
| [ADR-0029](0029-gifts-import-as-sql-script.md) | The gifts sheet is imported once by a hand-run SQL script, with no import code in the module | backend · Gifts module, data migration | Accepted | 2026-11-26 |
| [ADR-0030](0030-limit-carry-over-like-the-sheet.md) | Overspend carries over like the sheet, computed on read from a start day | backend · Expenses module, budget | Accepted (part superseded) | 2026-11-26 |
| [ADR-0031](0031-planned-expenses-for-the-forecast.md) | Planned expenses are their own table and are recorded into real expenses | backend · Expenses module, budget | Accepted | 2026-11-26 |
| [ADR-0032](0032-every-rule-checked-by-a-test.md) | Every backend rule is checked by a test, or marked review-only with a reason | backend · rules, CI | Accepted | 2026-11-26 |
| [ADR-0033](0033-todos-module-model.md) | To-dos get their own Todos module; steps live inside the task, categories are data | backend · Todos module | Accepted | 2026-11-26 |
| [ADR-0034](0034-shopping-module-model.md) | The Shopping module keeps one item table; list, cart and history are computed on read | backend · Shopping module | Accepted | 2026-11-26 |
| [ADR-0035](0035-text-parsing-and-department-matching.md) | Text parsing and department matching are pure domain services ported from the bot, with learned keywords | backend · Shopping module | Accepted | 2026-11-26 |
| [ADR-0036](0036-notifications-module-and-telegram-webhook.md) | One family Telegram bot in a Notifications module, with a webhook and digests through the outbox | backend · Notifications module, integration | Accepted | 2026-11-26 |
| [ADR-0037](0037-scheduler-github-actions-cron.md) | A GitHub Actions cron calls the ticks every 15 minutes | backend · background work, delivery | Accepted (amended) | 2026-11-26 |
| [ADR-0038](0038-integration-events-through-the-outbox.md) | Modules tell each other about changes through integration events in the outbox | backend · module communication | Accepted | 2026-11-26 |
| [ADR-0039](0039-telegram-chats-linked-from-telegram.md) | Telegram chats are linked from Telegram with one tap, not configured | backend · Notifications module | Accepted | 2026-11-26 |
| [ADR-0040](0040-single-vite-app-without-nx.md) | The web app is one Vite React app, without an Nx workspace | web · structure, tooling | Accepted | 2026-11-26 |
| [ADR-0041](0041-react-spa-mui-react-query.md) | A React single-page app with Material UI and TanStack Query, never indexed | web · framework, state | Accepted | 2026-11-26 |
| [ADR-0042](0042-typed-client-from-openapi.md) | The web app calls the API only through a typed client generated from the contract | web · API access | Accepted | 2026-11-26 |
| [ADR-0043](0043-feature-folders-checked-in-ci.md) | Feature folders with boundaries checked in CI by our own script | web · structure | Accepted | 2026-11-26 |
| [ADR-0044](0044-blue-coat-theme-and-berry-style-shell.md) | The «Синій плащ» theme with light, dark and system modes, in a Berry-style dashboard frame | web · UI, design | Accepted | 2026-11-26 |
| [ADR-0045](0045-section-pages-as-tabs-with-state-in-the-url.md) | A section's pages are tabs, and the month and filters live in the URL | web · navigation, state | Accepted | 2026-11-26 |
| [ADR-0046](0046-editing-in-dialogs-with-idempotency-and-versions.md) | Editing happens in dialogs, with an `Idempotency-Key`, `If-Match` versions and signed colours | web · forms, writes | Accepted (amended) | 2026-11-26 |
| [ADR-0047](0047-home-page-as-a-registry-of-section-summaries.md) | The home page shows one section summary at a time, picked from a registry | web · home page | Accepted | 2026-11-26 |
| [ADR-0048](0048-writes-refresh-their-backend-module.md) | A write refreshes every query of its backend module | web · server state | Accepted | 2026-11-26 |
| [ADR-0049](0049-every-rule-has-a-check.md) | Every web rule has an automated check, or a written reason why it is review only | web · rules, CI | Accepted | 2026-11-26 |
| [ADR-0050](0050-todos-grouped-list-quick-add-optimistic-done.md) | To-dos are a list grouped by day, with quick add, an optimistic done tick and steps saved at once | web · Todos section | Accepted (amended the same day: a heading per day and a date filter) (amended) | 2026-11-26 |
| [ADR-0051](0051-live-shared-list-with-optimistic-ticks-and-polling.md) | The shopping list is live through optimistic ticks and 20-second polling | web · Shopping section, server state | Accepted (part superseded) | 2026-11-26 |
| [ADR-0052](0052-deep-link-opens-a-record.md) | A deep link opens one record through a query parameter on its list (`?gift=<id>`) | web · navigation | Accepted | 2026-11-26 |
| [ADR-0053](0053-post-deploy-smoke-reads-every-section.md) | Tests use real-format secrets, outside clients run for real, and the deploy reads every section | repository · testing, delivery | Accepted (amended) | 2026-11-27 |
| [ADR-0054](0054-mit-license.md) | The code is published under the MIT License | repository · licence | Accepted | 2026-11-27 |
| [ADR-0055](0055-conventional-branch-names.md) | Branch names follow Conventional Branch, checked in CI | repository · git process | Accepted | 2026-11-27 |
| [ADR-0056](0056-conventional-commit-pr-titles.md) | Commits and pull request titles follow Conventional Commits, checked in CI; no AI attribution | repository · git process | Accepted | 2026-11-27 |
| [ADR-0057](0057-google-sign-in-with-server-sessions.md) | Google sign-in for the family, server-side sessions, every endpoint closed by default | backend · Identity module, security | Accepted (amended) | 2026-11-27 |
| [ADR-0058](0058-ukrainian-user-facing-texts.md) | Texts the API and the bot write for people are Ukrainian, kept in place | backend · texts | Accepted | 2026-11-27 |
| [ADR-0059](0059-allowlist-position-says-who-the-member-is.md) | The position on the allowlist says which family member signed in | backend · Identity module | Accepted | 2026-11-27 |
| [ADR-0060](0060-notes-module-model.md) | Notes about each other get their own Notes module; one note is one statement | backend · Notes module | Accepted | 2026-11-27 |
| [ADR-0061](0061-current-member-through-identity-contracts.md) | Other modules learn who is signed in only through `Identity.Contracts` | backend · module boundaries, security | Accepted | 2026-11-27 |
| [ADR-0062](0062-limit-amounts-kept-by-month.md) | Limit amounts are kept by the period they start in, so a change never rewrites the past | backend · Expenses module, budget | Accepted | 2026-11-27 |
| [ADR-0063](0063-web-push-next-to-telegram.md) | Web Push with VAPID next to Telegram, sent by the API itself | backend · Notifications module, integration | Accepted | 2026-11-27 |
| [ADR-0064](0064-external-cron-and-scheduler-heartbeat.md) | cron-job.org calls the ticks, the GitHub cron is the backup, and the API keeps a heartbeat | backend · background work, operations | Accepted | 2026-11-27 |
| [ADR-0065](0065-telemetry-in-application-insights.md) | Telemetry goes to Application Insights through OpenTelemetry; alerts stay free | backend · observability | Accepted | 2026-11-27 |
| [ADR-0066](0066-separate-deploy-check-key.md) | The deploy check reads with its own key; the scheduler key only runs the ticks | backend · security | Accepted | 2026-11-27 |
| [ADR-0067](0067-ukrainian-interface.md) | The interface is Ukrainian, with strings in place and one locale constant | web · language | Accepted | 2026-11-27 |
| [ADR-0068](0068-sign-in-gate-with-google-button-and-bearer-token.md) | A sign-in gate with the Google button, and the session token as a bearer header from `localStorage` | web · sign-in, security | Accepted | 2026-11-27 |
| [ADR-0069](0069-pages-start-on-the-signed-in-person.md) | Pages start on the signed-in person; switching by hand stays | web · navigation, identity | Accepted | 2026-11-27 |
| [ADR-0070](0070-notes-section-person-tabs-me-first.md) | «Про нас» is a section of its own with person tabs, «про мене» first | web · Notes section | Accepted (part superseded) | 2026-11-27 |
| [ADR-0071](0071-limit-change-applies-from-a-month.md) | A limit change says from which month it applies | web · Expenses, settings | Accepted | 2026-11-27 |
| [ADR-0072](0072-phone-more-sheet-in-the-bottom-bar.md) | The phone's bottom bar ends with «Ще», a sheet with every other page | web · navigation, phone | Accepted | 2026-11-27 |
| [ADR-0073](0073-phone-touch-targets-and-keyboard.md) | Phone tap targets of 44px in the theme, rows that never squeeze, room for the keyboard | web · UI, phone | Accepted | 2026-11-27 |
| [ADR-0074](0074-service-worker-with-update-prompt.md) | A service worker precaches the app and waits for «Оновити» | web · PWA, offline, push | Accepted | 2026-11-27 |
| [ADR-0075](0075-offline-cache-and-queued-writes.md) | The query cache is kept in IndexedDB; a few writes wait for the network | web · offline, data | Accepted (amended) | 2026-11-27 |
| [ADR-0076](0076-session-max-age-and-sign-out-everywhere.md) | A session ends 90 days after sign-in at the latest; a member can sign out everywhere | backend + web · Identity, security | Accepted | 2026-11-28 |
| [ADR-0077](0077-typed-ids-for-every-entity.md) | Every entity has its own typed id | backend · Domain, all modules | Accepted | 2026-11-28 |
| [ADR-0078](0078-value-objects-and-checked-aggregate-roots.md) | Value objects are record structs, aggregate roots are checked | backend · Domain, all modules | Accepted | 2026-11-28 |
| [ADR-0079](0079-one-documentation-folder.md) | All documentation in one root folder | repository · documentation | Accepted (amended) | 2026-11-30 |
| [ADR-0080](0080-one-adr-series-in-the-full-template.md) | One ADR series in `docs/adr/`, every record in the full template | repository · documentation | Accepted | 2026-12-01 |
