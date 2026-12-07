# Gifts module

The household's gift wishlist: ideas for учасник А, учасник Б or both («Вместе»), with variants, occasions and priorities,
an archive of what was given, the gift categories and the personal details («нюансы») such as ring or shoe size. It
replaces the Google Sheet «🎁 Список подарков». The module was added in
[ADR-0020](../adr/0020-gifts-module-model.md); its data comes over once by a hand-run SQL script
([Gifts design decisions](gifts.md#the-gifts-sheet-is-imported-once-by-a-hand-run-sql-script-with-no-import-code-in-the-module)). Specification and audit:
[specs/gifts/001-gifts-module](../specs/backend/gifts/001-gifts-module/README.md).

Code: [`src/Modules/Gifts`](../../api/src/Modules/Gifts). Schema: `gifts`.

## Model

```mermaid
classDiagram
    class Gift {
        GiftId Id
        Recipient Recipient
        string Name
        CategoryId CategoryId
        Priority Priority
        decimal? Price
        string? Link
        GiftStatus Status
        DateOnly? GiftedOn
        string? Occasion
        DateOnly? OccasionDate
        string? Notes
        Recipient? Giver
        DateOnly? BuyBy
        DateTimeOffset CreatedAtUtc
        uint Version
    }
    class GiftVariant {
        GiftVariantId Id
        string? Title
        string Link
        decimal? Price
        int SortOrder
    }
    class Category {
        CategoryId Id
        string Name  unique
        int SortOrder
    }
    class Detail {
        DetailId Id
        Recipient Recipient
        string Label
        string Value
        int SortOrder
        uint Version
    }
    Gift *-- "0..20" GiftVariant : owns, replaced as a whole
    Gift --> Category : CategoryId (FK, restrict)
```

| Concept | Meaning | In the old sheet |
| --- | --- | --- |
| `Gift` | One gift idea; the aggregate root. | a row |
| `GiftVariant` | Another shop or model of the same gift, with its own link ([Gifts design decisions](gifts.md#gift-variants-are-part-of-the-gift-and-are-replaced-as-a-whole-on-each-edit)). | «Другие варианты» lines in the notes |
| `Recipient` | `Maria`, `Vitaliy` or `Together` (things for both or for the home). | «Для кого» |
| `Priority` | `High` («🔥 Очень хочу»), `Normal` («⭐ Хочу»), `Someday` («💭 Когда-нибудь»). | the priority column |
| `GiftStatus` | `Wanted` (the list), `Gifted` (given or bought), `Dropped` (no longer wanted); the last two are the archive ([Gifts design decisions](gifts.md#a-gifted-or-dropped-gift-moves-to-an-archive-by-its-status)). | «Куплено» greyed the row out |
| `Category` | What kind of gift; data edited in settings ([Gifts design decisions](gifts.md#gift-categories-are-editable-data-with-a-seeded-start)). | the category column |
| `Detail` | A labelled fact about a person, such as «Кольцо» = «18,5–19,0» ([Gifts design decisions](gifts.md#personal-details-are-reference-data-of-the-gifts-module-shown-read-only-on-the-home-page)). | «нюансы» |
| `GiftsSummary` | A read model for the home page, never stored. | none |
| `Version` | PostgreSQL `xmin` ([ADR-0019](../adr/0019-row-version-via-xmin-for-edits.md)). | none |

Rules (in `Gifts.Domain`, tested in `tests/UnitTests/Gifts`):

- A name is trimmed, 1–200 characters. The category must exist (`404` `gifts.category_not_found`).
- A price is optional (`null` = unknown); when present it is greater than 0, at most 10 000 000, with at most two
  digits after the point (`gifts.price_invalid`). The same for a variant's price.
- A link is an absolute `http` or `https` address of at most 2000 characters (`gifts.link_invalid`); empty means none.
- A gift has at most 20 variants (`gifts.too_many_variants`); each has a valid link, an optional title (trimmed,
  ≤ 200) and an optional price (`gifts.variant_invalid`). Create and update send the whole list; an update replaces it
  and gives the variants new ids.
- The occasion is trimmed, ≤ 100, empty means none; its date lies in 2000–2100. Notes are trimmed, ≤ 2000.
- A new gift is `Wanted`. An edit keeps the status and the gifted day. The status change sets `gifted_on` only for
  `Gifted`: the day sent, else the day it already had, else today in `Europe/Kyiv` (`gifts.gifted_on_out_of_range`
  outside 2000–2100); any other status clears it, and a `giftedOn` sent with it is ignored.
- «Кто дарит» (`giver`: `Maria`, `Vitaliy`, `Together` or none) and «Купить до» (`buyBy`, a day in 2000–2100,
  `gifts.buy_by_out_of_range`) are optional. A `Wanted` gift with both is **planned**: Todos keeps a to-do for the
  giver and the Telegram bot reminds them 14 days before ([specs/gifts/002](../specs/backend/gifts/002-gift-purchase-todo/README.md)).
- Create, update, status change and delete compare the plan before and after (`Purchases/PurchasePlan`) and publish
  `GiftPurchasePlanned` (planned, or its name, recipient, giver or date changed) or `GiftPurchaseClosed` (gifted,
  dropped, unplanned, deleted) to the module's outbox in the same save ([ADR-0026](../adr/0026-integration-events-through-the-outbox.md)).
- `TodoTaskCompleted` from Todos (a gift's to-do ticked done) moves a `Wanted` gift to `Gifted` with today's date
  (`Purchases/TodoTaskCompletedHandler`); anything else is left alone.
- A category name is trimmed, 1–100 and unique (`409` `gifts.category_name_taken`); a used category cannot be deleted
  (`409` `gifts.category_in_use`). A new category goes to the end (last sort order + 10).
- A detail has a label (1–100) and a value (1–200), both trimmed; a new one goes to the end of its recipient's list.

Summary rules (`Features/Summary/`):

- Per recipient (always `Maria`, `Vitaliy`, `Together`, in that order) and in `total`: `wantedCount`,
  `wantedPriceSum` (known prices only), `wantedWithoutPrice`, `highCount` (wanted `High`), `giftedCount` and
  `giftedPriceSum` (`Gifted` only). `Dropped` gifts count nowhere.
- `topWanted`: up to five wanted `High` gifts per recipient, in the active list's order.
- `upcoming`: up to five wanted gifts with an occasion date today (Kyiv) or later, nearest first.
- `details`: all details, by recipient then position.
- Computed on every request from one read of the non-dropped gifts and one of the details.

## Use cases

| Area | Commands | Queries |
| --- | --- | --- |
| `Features/Items` | `CreateGift`, `UpdateGift`, `DeleteGift`, `ChangeGiftStatus` | `ListGifts` |
| `Features/Categories` | `CreateCategory`, `RenameCategory`, `DeleteCategory` | `ListCategories` |
| `Features/Details` | `CreateDetail`, `UpdateDetail`, `DeleteDetail` | `ListDetails` |
| `Features/Summary` | | `GetGiftsSummary` (the arithmetic in the pure `SummaryFigures` beside the handler, its response records in `Summary/Report/`) |

- **Creates** (gift, category, detail) take an `Idempotency-Key`; the key, the kind (`gift`, `category`, `detail`), a
  SHA-256 fingerprint and the new id are saved in `gifts.create_requests` in the same transaction
  (`Application/Idempotency/`, [ADR-0007](../adr/0007-idempotency-key-for-creates.md)). Same key and data:
  the first id; other data or kind: `409` `gifts.idempotency_key_reused`; a racing copy is answered like a repeat.
- **Edits** of gifts and details and the **status change** carry the version in `If-Match`; a mismatch or a row changed
  meanwhile answers `409` `gifts.changed_meanwhile`, a missing version `400`. Category renames and all deletes carry
  none.
- Unknown ids answer `404` (`gifts.gift_not_found`, `gifts.category_not_found`, `gifts.detail_not_found`).

## Layers

| Project | What is there |
| --- | --- |
| `Gifts.Domain` | `Wishlist/` (`Gift`, `GiftVariant`, `VariantDraft`, `GiftStatus`, `Priority`, `GiftErrors`), `Categories/` (`Category`, errors), `People/` (`Recipient`, `Detail`, errors). No EF Core, no ASP.NET Core. |
| `Gifts.Application` | `IGiftsDbContext` (the unit of work, also `Publish` to the outbox), `HouseholdDay` (today in Kyiv), `Idempotency/`, `Purchases/` (the purchase plan and its events, `GiftsDigest` for the bot, the handler of `TodoTaskCompleted`, `GiftLinks`), and one folder per use case under `Features/` (table above); `Features/Items/VariantDraftValidator` (shared shape of a variant), `Features/Categories/CategoryNames` (the unique-name index). |
| `Gifts.Infrastructure` | `GiftsDbContext` (schema `gifts`; marks a gift modified when only its variants changed), configurations in `Persistence/Wishlist/` (gifts with owned variants, create requests) and `Persistence/Reference/` (categories with `CategorySeed`, details), migrations in `Persistence/Migrations/`, the development initializer. |
| `Gifts.Api` | `GiftsModule` (`AddGiftsModule`, `MapGiftsModule`), endpoints in `Endpoints/Items/`, `Endpoints/Status/` (status change and summary), `Endpoints/Categories/`, `Endpoints/Details/`, and `GiftVersionHeader` (reads `If-Match`). |
| `Gifts.Contracts` | `GiftPurchasePlanned`, `GiftPurchaseClosed` (events for Todos), `IGiftsDigest` and `GiftPurchase` (read by Notifications), `GiftParty`. |

## Database

Schema `gifts`, migration history in `gifts.__ef_migrations_history`. Migrations: `Initial`, `GiftPurchasePlan` (giver, buy-by, outbox). The names are fixed:
the import SQL writes into them.

| Table | Columns | Indexes and keys |
| --- | --- | --- |
| `categories` | `id`, `name` (100), `sort_order` | `ux_categories_name` unique; 11 rows inserted by `Initial` |
| `gifts` | `id`, `recipient` (16), `name` (200), `category_id`, `priority` (16), `price` numeric(12,2) null, `link` (2000) null, `status` (16), `gifted_on` date null, `occasion` (100) null, `occasion_date` date null, `notes` (2000) null, `giver` (16) null, `buy_by` date null, `created_at_utc` timestamptz | `fk_gifts_categories` (restrict), `ix_gifts_category_id`, `ix_gifts_status` |
| `gift_variants` | `id`, `gift_id`, `title` (200) null, `link` (2000), `price` numeric(12,2) null, `sort_order` | `fk_gift_variants_gifts` (cascade), `ix_gift_variants_gift_id` |
| `details` | `id`, `recipient` (16), `label` (100), `value` (200), `sort_order` | `ix_details_recipient_sort_order` |
| `create_requests` | `key` (100), `kind` (20), `fingerprint` (64), `entity_id`, `created_at_utc` | primary key `key` |
| `outbox_messages` | the shared outbox table ([ADR-0006](../adr/0006-outbox-with-scheduled-tick.md)) | |

Seeded categories (fixed ids, see `CategorySeed`): Техника 10, Дом и уют 20, Кухня 30, Мебель 40, Ванная 50, Одежда и
аксессуары 60, Украшения 70, Уход и здоровье 80, Спорт 90, Хобби и игры 100, Другое 110. `Version` of gifts and
details is `xmin`, without a column of its own.

## HTTP API

All under `/api/gifts`, tag `Gifts`, behind sign-in like every module
([ADR-0037](../adr/0037-google-sign-in-with-server-sessions.md)). Every write uses the `PublicWrite` rate limit and can
answer `429`.

| Operation | Route | Notes |
| --- | --- | --- |
| `listGifts` | `GET /api/gifts/items?archived=false\|true` | `false` (default): `Wanted`, by priority, nearest occasion (none last), creation. `true`: `Gifted` and `Dropped`, latest `giftedOn` first (none last), then newest. Items carry `version`, `categoryName` and `variants`. Unpaged. |
| `createGift` | `POST /api/gifts/items` | Body `GiftRequest` (no status), header `Idempotency-Key`. `201` with `{ id }`. |
| `updateGift` | `PUT /api/gifts/items/{id}` | Same body, header `If-Match`. Keeps the status. `204`. |
| `deleteGift` | `DELETE /api/gifts/items/{id}` | With its variants. `204`. |
| `changeGiftStatus` | `PUT /api/gifts/items/{id}/status` | Body `{ status, giftedOn? }`, header `If-Match`. `204`. |
| `listGiftCategories` | `GET /api/gifts/categories` | In `sortOrder`. |
| `createGiftCategory` | `POST /api/gifts/categories` | Body `{ name }`, header `Idempotency-Key`. `201`. |
| `renameGiftCategory` | `PUT /api/gifts/categories/{id}` | Body `{ name }`. `204`. |
| `deleteGiftCategory` | `DELETE /api/gifts/categories/{id}` | `409` while used. `204`. |
| `listGiftDetails` | `GET /api/gifts/details` | By recipient (member A, member B, Together), then position; each with `version`. |
| `createGiftDetail` | `POST /api/gifts/details` | Body `{ recipient, label, value }`, header `Idempotency-Key`. `201`. |
| `updateGiftDetail` | `PUT /api/gifts/details/{id}` | Same body, header `If-Match`. `204`. |
| `deleteGiftDetail` | `DELETE /api/gifts/details/{id}` | `204`. |
| `getGiftsSummary` | `GET /api/gifts/summary` | `recipients` (`recipient`, `counts`, `topWanted`), `total`, `upcoming`, `details`. See the summary rules. |

`GiftRequest` is `{ recipient, name, categoryId, priority, price?, link?, occasion?, occasionDate?, notes?, variants:
[{ title?, link, price? }], giver?, buyBy? }`; `GiftItem` carries `giver` and `buyBy` too. Schema names start with `Gift`/`Gifts` (`GiftCategoryItem`, `GiftDetailItem`,
`CreatedGiftsEntry` …), since two modules' types with one name would merge into one OpenAPI schema; an architecture
test (`ContractSchemaNameTests`) keeps them apart.

## The one-time import

There is no import endpoint. The coordinator runs an SQL script by hand after the deploy that applies `Initial`: fixed
ids, the seeded category ids, `ON CONFLICT DO NOTHING` on every insert, variants parsed from the notes' «Другие
варианты» lines ([Gifts design decisions](gifts.md#the-gifts-sheet-is-imported-once-by-a-hand-run-sql-script-with-no-import-code-in-the-module)). The script stays outside the repository.

## Tests

- Unit: `tests/UnitTests/Gifts/Domain` (gift rules, variants, status and the Kyiv day, categories and details) and
  `tests/UnitTests/Gifts/Input` (validators), `tests/UnitTests/Gifts/Summary` (the summary's counts, sums, 🔥 wishes and
  upcoming occasions with a fixed "today"): `dotnet test tests/UnitTests --filter "FullyQualifiedName~UnitTests.Gifts"`.
- Integration (PostgreSQL): `tests/IntegrationTests/Api/Gifts` (`GiftsApiTests`, `GiftsSettingsApiTests`, and
  `GiftsRaceApiTests`: an edit, a status change and a detail edit raced by another edit, a category delete raced by a
  new gift in it, each a `409` through `TestHost/RacingGiftsDb`):
  `dotnet test tests/IntegrationTests --filter "FullyQualifiedName~Gifts"`.
- Architecture: covered by every test in `tests/ArchitectureTests`, which find the module by its folder.

## Design decisions

Choices that shape only this part of the system. Decisions that cross modules or are hard to reverse are
[architecture decision records](../adr/README.md).

### Gift variants are part of the gift and are replaced as a whole on each edit

*Decided 2026-11-26; was ADR-0025 before the ADR log was trimmed on 2026-12-01.*

One gift often has several candidates: other shops or models, each with a link and sometimes a price. In the sheet they
were lines like «Другие варианты: …» inside the notes, hard to read and impossible to open from a phone. The family
wants to add and remove them easily. A gift has at most a handful of variants.

**Options weighed:**

- A. `GiftVariant` entity inside the `Gift` aggregate, owned collection, list replaced on update (chosen): variant ids change on each edit
- B. Variants as a separate aggregate with own endpoints: more requests and races
- C. Variants as JSON in a column of `gifts`: the import and queries must parse JSON

**Decision:**

- `GiftVariant`: optional title (≤ 200), link (required, absolute `http`/`https`, ≤ 2000), optional price, position;
  at most 20 per gift.
- Stored in `gifts.gift_variants` (`gift_id` foreign key, `ON DELETE CASCADE`), mapped as an EF Core owned collection:
  no `DbSet`, no endpoint of its own.
- Create and update send the whole ordered list; an update replaces the stored list (target values, not deltas), so a
  repeat changes nothing visible. Variant ids are new after every update.
- A change of the variants alone moves the gift's version: the `DbContext` marks the gift modified, so the `xmin` check
  covers the whole aggregate.

**Consequences:**

- **Better:** one request edits a gift completely; no separate variant API.
- **Worse / accepted cost:** an edit deletes and inserts up to 20 rows (negligible); variant ids are not stable, so
  "bought this variant" would first need a stable key.

**Revisit when:**

- Something must refer to one variant over time (then give variants a stable key).

### A gifted or dropped gift moves to an archive by its status

*Decided 2026-11-26; was ADR-0026 before the ADR log was trimmed on 2026-12-01.*

In the sheet a bought gift was greyed out («Куплено») and stayed among the wanted ones, so the list grew with things
that no longer needed attention. The family wants a gifted or bought item to move to «Подаренные», to drop an idea, and
to move it back. What was given is useful next year.

**Options weighed:**

- A. A `GiftStatus` on the gift (`Wanted`, `Gifted`, `Dropped`) with its own status operation (chosen)
- B. Delete gifted rows: history lost
- C. A separate archive table: moving rows between tables, two shapes

**Decision:**

- A new gift is `Wanted`; an edit keeps the status.
- `PUT /api/gifts/items/{id}/status` with the version in `If-Match` sets a target value, so a repeat changes nothing.
- `gifted_on` is set only while `Gifted`: the day sent, else the day the gift already has, else today in `Europe/Kyiv`.
  Any other status clears it.
- `GET /api/gifts/items?archived=false` returns `Wanted` by priority, nearest occasion and creation; `archived=true`
  returns `Gifted` and `Dropped`, latest gifted day first. Index `ix_gifts_status` serves both.
- The summary counts `Gifted` gifts and their known prices; `Dropped` counts nowhere.

**Consequences:**

- **Better:** the active list stays short; the archive remembers.
- **Worse / accepted cost:** "today" follows the household's time zone; `gifted_on` without `Gifted` is prevented by the
  domain, not by a database check.

**Revisit when:**

- The archive needs search or years of history to stay fast (an index on `gifted_on`).

### Gift categories are editable data with a seeded start

*Decided 2026-11-26; was ADR-0027 before the ADR log was trimmed on 2026-12-01.*

The sheet sorted gifts into categories (Техника, Дом и уют, Кухня …). The family wants to add, rename and delete them
in the section's settings. Expenses has its own categories, which mean something else (what money was spent on).

**Options weighed:**

- A. `gifts.categories` table, 11 rows seeded with fixed ids, edited in the app; delete refused while used (chosen): no merge operation
- B. An enum: every change is a deploy
- C. Share the expense categories: different meaning; cross-module coupling
- D. Free-text category on the gift: typos split categories

**Decision:**

- `gifts.categories` (`id`, `name` unique ≤ 100, `sort_order`), owned by Gifts.
- The first migration inserts 11 starting categories with fixed ids (sort orders 10–110); the seed is never edited.
- Add (at the end: last sort order + 10, `Idempotency-Key`), rename (a target value, no version), delete. A taken name
  answers 409 `gifts.category_name_taken` (unique index `ux_categories_name`).
- A category used by any gift, archived ones included, cannot be deleted: 409 `gifts.category_in_use`. The handler
  checks first; the `restrict` foreign key refuses a racing delete, answered with the same 409.

**Consequences:**

- **Better:** categories change without a release and are never dangling.
- **Worse / accepted cost:** deleting a used category means moving its gifts first.

**Revisit when:**

- Merging categories becomes a regular task (then a merge operation).

### Personal details are reference data of the Gifts module, shown read-only on the home page

*Decided 2026-11-26; was ADR-0028 before the ADR log was trimmed on 2026-12-01.*

Choosing a gift needs small facts about the person: ring size, necklace and bracelet length, clothes and shoe sizes
(«нюансы / детали»). The sheet kept them in a corner. The family wants them on the home page next to the gifts summary,
but edited in one place only. They are personal data (body sizes).

**Options weighed:**

- A. A small `Detail` aggregate in Gifts: recipient, label, value, position, version (chosen)
- B. A profile in the Identity module: Identity did not exist yet; the facts serve gifts, not sign-in
- C. Free text in the module settings: cannot be listed per person

**Decision:**

- `Detail`, table `gifts.details`: recipient, label (≤ 100, such as «Кольцо»), value (≤ 200, such as «18,5–19,0»),
  `sort_order`, `xmin` version.
- Added, edited (`If-Match`) and deleted only through `/api/gifts/details`, used only on the «Настройки» tab.
- `GET /api/gifts/summary` includes all details by recipient and position; the home page shows them without edit
  controls.

**Consequences:**

- **Better:** one source for sizes, visible where gifts are chosen.
- **Worse / accepted cost:** personal data are kept until deleted and are never logged; since
  [ADR-0037](../adr/0037-google-sign-in-with-server-sessions.md) they are readable only with a family session.

**Revisit when:**

- Details are needed outside gifts (then move them to a profile).

### The gifts sheet is imported once by a hand-run SQL script, with no import code in the module

*Decided 2026-11-26; was ADR-0029 before the ADR log was trimmed on 2026-12-01.*

The «🎁 Список подарков» sheet holds 91 gifts, their links, variants hidden in the notes, and the details. They must
reach production once, when the module goes live, and the sheet then stops being used. For Expenses the import was a
keyed endpoint ([Expenses design decisions](expenses.md#the-google-sheet-is-imported-once-through-a-keyed-idempotent-command)) because that sheet kept growing for a while; even there the
rows reached production as a SQL dump.

**Options weighed:**

- A. A SQL script made outside the repository, `ON CONFLICT DO NOTHING`, run by hand in DBeaver (chosen): conversion not covered by tests
- B. A keyed import endpoint like Expenses: code and a key for a single run
- C. Type the 91 gifts in on the site: typing mistakes, variants lost

**Decision:**

- No import endpoint, key or code in the Gifts module.
- The sheet is converted once into a SQL script outside the repository: inserts into `gifts.gifts`,
  `gifts.gift_variants` and `gifts.details` with fixed ids and the seeded category ids, each with `ON CONFLICT DO NOTHING`.
- Lines of «Другие варианты» in the notes become `gift_variants` rows in order; the rest stays in `notes`. Rows marked
  «Куплено» become `Gifted`.
- The script runs locally first (counts compared with the sheet), then against production after the deploy that applies
  the module's `Initial` migration.
- The module depends on the import only through fixed table and column names.

**Consequences:**

- **Better:** nothing to maintain after the move; no secret to set and remove.
- **Worse / accepted cost:** the conversion is checked by comparing counts, not by tests; a schema change of these
  tables before the import must keep the script working. Gifts added on the site before the import cannot collide (the
  app uses UUID v7 ids).

**Revisit when:**

- Not applicable after the import; a future import of other data chooses again between A and B by how often it runs.
