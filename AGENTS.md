# AI navigation: home

A short entry point for working in this repository. The code and its documentation define the actual architecture,
rules and commands; read only the sources the current task needs. This file applies to the whole repository.

## Product

A private family site that replaces Google Sheets and Telegram bots: expenses, shopping
list, to-dos (member A / member B / Shared), gift wishlist. Today: the platform (health and status) and the Expenses module (expenses, incomes and the «Копилка» savings jar,
imported from the old Google Sheet and now added, edited and deleted on the site, plus spending limits with the sheet's
carry-over of overspend, expenses marked outside the limits, planned expenses for a month forecast, the savings goal
and a computed month summary that replace the sheet's «Бюджет» and «Сводка» tabs, see
[docs/modules/expenses.md](docs/modules/expenses.md)), the Shopping module (the shared list with quick add
from text, automatic departments, a self-emptying cart, history, frequent items and editable departments and
keywords, replacing the «🛒 Список покупок» sheet and its bot, see
[docs/modules/shopping.md](docs/modules/shopping.md)), the Gifts module (the gift wishlist for member A,
member B or both, with variants, an archive of what was given, gift categories, the personal details «нюансы» and a
summary for the home page, see [docs/modules/gifts.md](docs/modules/gifts.md)) and the Todos module (tasks for either member or both
with steps, statuses, priorities, editable categories, an archive and a home page summary, replacing the «✅ Список
дел» sheet, see [docs/modules/todos.md](docs/modules/todos.md)); gifts with a giver and a buy-by date become
to-dos and close themselves when the to-do is done; and the Notifications module, the family Telegram bot (morning
to-dos, gift reminders, the evening shopping list, weekly and monthly expenses summaries, run by the cron-job.org scheduler with a GitHub Actions cron as backup ([ADR-0043](docs/adr/0043-external-cron-and-scheduler-heartbeat.md)),
also sent as Web Push to the devices where push is on,
see [docs/modules/notifications.md](docs/modules/notifications.md)); the Notes module (what the family members
like, dislike and should know about each other, by category, with who wrote each note taken from the session, see
[docs/modules/notes.md](docs/modules/notes.md)); the Identity module: Google sign-in for the family members only (an e-mail allowlist), server sessions, and every
endpoint closed by default ([ADR-0037](docs/adr/0037-google-sign-in-with-server-sessions.md), see
[docs/modules/identity.md](docs/modules/identity.md)). Not indexed, no SEO. UI text is Ukrainian ([ADR-0038](docs/adr/0038-ukrainian-user-facing-texts.md)); everything else (docs, comments, commits)
is English.

home-app is also the owner's pet project for architecture practice and AI features (an MCP server first): improvements
follow an architecture review against the quality targets, one pull request per finding.

## Project context

The repository follows [fullstack-modular-template](https://github.com/Weretik/fullstack-modular-template) in full; do
not simplify it because the project is small. One deviation: all documentation of both halves lives in the root
[docs/](docs/README.md), sorted by kind ([ADR-0052](docs/adr/0052-one-documentation-folder.md)).

- API: [README](api/README.md) (commands, adding a use case or a module), [architecture](docs/architecture/backend.md),
  [C4](docs/architecture/c4.md), modules ([Identity](docs/modules/identity.md), [Expenses](docs/modules/expenses.md), [Shopping](docs/modules/shopping.md), [Gifts](docs/modules/gifts.md),
  [Todos](docs/modules/todos.md), [Notes](docs/modules/notes.md), [Notifications](docs/modules/notifications.md)),
  [specs](docs/specs/backend/README.md), [rules](docs/rules/backend.md), [decisions](docs/adr/README.md),
  [contract](docs/contracts/openapi.json).
- Web: [README](web/README.md), [architecture](docs/architecture/web.md), [rules](docs/rules/web.md),
  [design rules](docs/rules/design.md) (every screen follows them), [specs](docs/specs/web/README.md), [decisions](docs/adr/README.md).
- Repository-wide: [decisions](docs/adr/README.md) (structure, hosting, database), [deployment](docs/deploy.md),
  [quality targets](docs/architecture/quality-targets.md) (every review, audit and design starts from them),
  [architecture analysis](docs/architecture-review/README.md) (method, fixes, case study; the latest review: [2026-11-29, after](docs/architecture-review/2026-11-29-review-after.md), the baseline [2026-11-27, before](docs/architecture-review/2026-11-27-review-before.md)).

A new lasting decision (a module, an external system, a way of running work, hosting, authentication, a state or
transport approach, or a rule CI enforces) gets an ADR in the same change: the next number in
[docs/adr](docs/adr/README.md), written from [the template](docs/adr/template.md) with every section filled
([ADR-0053](docs/adr/0053-one-adr-series-in-the-full-template.md)), plus a C4 update for the backend. A choice inside
one module or one screen is not an ADR: it goes to the «Design decisions» section of the module page or of
`docs/architecture/web.md` / `docs/rules/design.md`.

## Context search order

1. The half's architecture and rules, then the module or feature folder.
2. Search code in `api/src`, `api/tests`, `web/src` first; documentation only in the matching section.
3. Package versions come from `api/Directory.Packages.props` and `web/package.json`, not from documentation.
4. Keep `rg` scoped to a path.

## Commands

- API build (regenerates `docs/contracts/openapi.json`): `cd api && dotnet build HomeApp.slnx`.
- API focused test: `dotnet test api/tests/UnitTests --filter "FullyQualifiedName~<Name>"`; architecture tests:
  `dotnet test api/tests/ArchitectureTests` (fast).
- Integration tests need Docker (`dotnet test api/tests/IntegrationTests`); do not run them unless asked, CI does.
- Web: `cd web && npm run typecheck && npm run lint && npm test && npm run architecture:structure`.
- After a backend contract change: `cd web && npm run contracts:generate`, commit the generated file with the change.

A small fix that restores documented behavior needs no SDD, file map or audit: fix it, run the focused test, describe
it briefly.

## Feature delivery order (mandatory)

Every feature, above all a new one, goes in this order ([ADR-0015](docs/adr/0015-sdd-first-feature-delivery.md)):

1. **SDD first:** backend and frontend specifications from the templates in
   [Weretik/obsidian](https://github.com/Weretik/obsidian) (`Templates/backend-sdd`, `Templates/frontend-sdd`), stored
   in [docs/specs/backend](docs/specs/backend/README.md) and [docs/specs/web](docs/specs/web/README.md); ADRs for every new lasting decision in the same change.
2. **Implementation** from the SDD, with tests and docs in the same change.
3. **Architecture audit** (`backend-code-audit`, `frontend-code-audit`, obsidian `Architecture/Checklists`): modules,
   layers, folders and files, component split and size, contract, data, idempotency. Fix or record every finding.
4. **Merge** only after the audit and green CI, on the user's explicit approval.

## Branch names

Every feature or fix gets a new branch from `main` named by Conventional Branch
([ADR-0036](docs/adr/0036-conventional-branch-names.md)): `<type>/<short-kebab-case-description>`, English,
lowercase letters, digits and hyphens, 3 to 6 words in the description.

- Types: `feat` (new feature), `fix` (bug), `hotfix` (urgent production fix), `refactor`, `perf`, `docs`, `test`,
  `chore` (infrastructure, dependencies, CI).
- Examples: `feat/order-history-export`, `fix/login-redirect-loop`, `chore/update-ci-node`.
- One feature across several repositories (for example home-app and obsidian) uses the same branch name in each.
- No `claude`, no random suffixes, hashes or dates; `dependabot/*` and `renovate/*` are allowed.
- The workflow `Branch name` (check `branch name`) fails a pull request from a branch that breaks the rule.

## Commits and pull requests

Commit messages and pull request titles follow Conventional Commits
([ADR-0036](docs/adr/0036-conventional-branch-names.md)): `<type>(<optional scope>): <description>`, English.
Pull requests are squash-merged, so the title becomes the commit on `main`.

- Types: the branch types above plus `build`, `ci`, `style`, `revert`; the scope is optional, lowercase kebab-case
  (a module or half: `expenses`, `web`, `api`, `ci`); `!` before the colon marks a breaking change.
- The description states the result, starts lowercase, has no trailing period; at most 100 characters (aim for 72).
- Examples: `fix(catalog): keep filter on reload`, `feat(todos): add due dates`, `ci: check pull request titles`.
- No AI attribution in commits or pull requests: no `Co-Authored-By` for an assistant, no session links, no
  "Generated with …" lines or attribution comments.
- The workflow `PR title` (check `pr title`) fails a pull request whose title breaks the rule; editing the title
  reruns it.

## Task routing

| Task | Skill or process | Project rules |
| --- | --- | --- |
| New or changed backend feature: specification | `backend-feature-spec` | [API rules](docs/rules/backend.md) |
| Implementing an accepted backend specification | `backend-feature-delivery` | [API README](api/README.md#add-a-use-case) |
| New or changed web feature: specification / implementation | `frontend-feature-spec` / `frontend-feature-delivery` | [Web rules](docs/rules/web.md) |
| One feature across API and web | `full-stack-feature-orchestrator` (only on explicit request for several agents) | both halves' rules |
| HTTP contract change | `backend-api-contract-sync`, then `frontend-api-contract-sync` | [ADR-0008](docs/adr/0008-openapi-generated-from-code.md), [ADR-0029](docs/adr/0029-typed-client-from-openapi.md) |
| Schema, migrations, seed data | `backend-database-change` | [API rules, Data](docs/rules/backend.md#data), [deployment](docs/deploy.md#database) |
| Code audit / remediation plan | `backend-code-audit`, `frontend-code-audit` / `*-remediation-plan` | architecture and rules |
| Verification before review / PR text | `backend-change-verification`, `frontend-change-verification` / `*-pr-handoff` | rules, Tests sections |
| Docs out of sync with code | `backend-docs-sync`, `frontend-docs-sync` | this file and the halves' docs |

## Boundaries

**API contract:** `docs/contracts/openapi.json` is generated from the code on every build and is the only
machine contract; never write it by hand. Every endpoint has `WithName` (unique camelCase), `WithSummary`,
`Produces<T>` for each body and `ProducesProblem`; the architecture tests and CI fail when the committed file differs
from the code. Merge order for a contract change: API, then regenerate the web client, then web.

**Folders:** at most 6 code files per folder; the seventh splits it by meaning into named subfolders of at least two
files. No empty folders, wrapper folders or one-file folders; only generated code (`Migrations/`, `generated/`) is
exempt. Tested in both halves. In `web/`, a component (`.tsx`) has at most 150 lines and any other module (`.ts`) at
most 200 (tests and generated code exempt); a longer file is split by responsibility (checked by
`npm run architecture:structure`).

**Modules:** a module uses another one only through its `Contracts`; `Domain` knows no EF Core or ASP.NET Core; one
schema per module, no foreign keys across schemas. Every entity has its own typed id (`readonly record struct NoteId(Guid Value)`) and the
Domain holds no bare `Guid`; commands, contracts and HTTP records keep `Guid` ([ADR-0050](docs/adr/0050-typed-ids-for-every-entity.md)). Value objects are `readonly record struct`; aggregate roots carry `IAggregateRoot`, only they get a `DbSet`, and parts change through their root ([ADR-0051](docs/adr/0051-value-objects-and-checked-aggregate-roots.md)). **Web features** never import each other and reach the API only
through `src/platform/client/api.ts` from their `*-api.ts`.

**Repeats and side effects:** creates that must not run twice take an `Idempotency-Key`; side effects outside the
transaction go through the outbox, and their handlers are safe to run twice.

**Configuration and secrets:** `ConnectionStrings__Database`, `Cors__Origins__0`, `OutboxTick__Key`, `DeployCheck__Key`, `Telegram__BotToken`, `WebPush__PublicKey`, `WebPush__PrivateKey`, `Identity__Google__ClientId`, `Identity__AllowedEmails__0/1`, `APPLICATIONINSIGHTS_CONNECTION_STRING` (set by Azure; telemetry is off without it) (and
`Expenses__Import__Key` only during an import) come from App Service environment variables; production migrations use
the `DATABASE_CONNECTION_STRING` secret of the GitHub `production` environment; the scheduler cron uses the GitHub
secret `SCHEDULER_KEY` (= `OutboxTick__Key`) and the deploy check the secret `DEPLOY_CHECK_KEY` (= `DeployCheck__Key`); locally from `dotnet user-secrets`; in CI from GitHub Actions secrets. Nothing secret in
`web/` (everything `VITE_*` ends up in the build). Never commit secrets.

Commits, pushes, branches, PRs and other remote actions only on the user's direct request. Keep unrelated working tree
changes. `main` deploys automatically, so only changes that pass the checks go to `main`.
