# Expenses module

The household's money: what the family members spend, receive and put aside, by category and person. It replaces the
Google Sheet «Учёт расходов» (and its Telegram bot), whose history starts on 1 October 2026. The module was added in
[ADR-0016](../adr/0016-expenses-module-model.md); its data came over from the sheet once, as
[Expenses design decisions](expenses.md#the-google-sheet-is-imported-once-through-a-keyed-idempotent-command) describes. Since then the entries are added and edited on the
site. The module also keeps the budget (spending limits, the monthly limit and the savings goal,
[Expenses design decisions](expenses.md#spending-limits-are-named-overlapping-sets-of-categories-stored-in-the-module)) and computes a month's summary from the entries
([Expenses design decisions](expenses.md#the-month-summary-is-computed-on-every-read-no-totals-are-stored)), with overspend carried into the next period like the
sheet ([Expenses design decisions](expenses.md#overspend-carries-over-like-the-sheet-computed-on-read-from-a-start-day)) and a forecast from planned expenses
([Expenses design decisions](expenses.md#planned-expenses-are-their-own-table-and-are-recorded-into-real-expenses)). Limit amounts are kept by the month (or quarter)
they start in, so changing a limit never rewrites earlier periods
([Expenses design decisions](expenses.md#limit-amounts-are-kept-by-the-period-they-start-in-so-a-change-never-rewrites-the-past)).

Code: [`src/Modules/Expenses`](../../api/src/Modules/Expenses). Schema: `expenses`. Specifications (SDD), one per feature:
[001 entries and the sheet import](../specs/backend/expenses/001-entries-and-sheet-import/README.md),
[002 savings jar](../specs/backend/expenses/002-savings-jar/README.md),
[003 budget settings and limits](../specs/backend/expenses/003-budget-settings-and-limits/README.md),
[004 month summary](../specs/backend/expenses/004-month-summary/README.md),
[005 forecast, carry-over, outside limits](../specs/backend/expenses/005-budget-forecast-carryover/README.md),
[006 limit amounts by month](../specs/backend/expenses/006-limit-amounts-by-month/README.md)
([index](../specs/backend/README.md)).

## Model

```mermaid
classDiagram
    class Category {
        CategoryId Id
        string Name  unique
        int SortOrder
    }
    class Expense {
        ExpenseId Id
        DateOnly Date
        Payer Payer
        CategoryId CategoryId
        decimal Amount
        PaymentMethod PaymentMethod
        string? Comment
        bool OutsideLimits
        string? ImportKey  unique
        DateTimeOffset CreatedAtUtc
        uint Version
    }
    class PlannedExpense {
        PlannedExpenseId Id
        DateOnly Month  first day
        string Name
        CategoryId CategoryId
        Payer Payer
        decimal Amount
        DateTimeOffset CreatedAtUtc
        uint Version
    }
    class Income {
        IncomeId Id
        DateOnly Date
        Person Person
        decimal Amount
        string? Comment
        string? ImportKey  unique
        DateTimeOffset CreatedAtUtc
        uint Version
    }
    class SavingsMovement {
        SavingsMovementId Id
        DateOnly Date
        Person Person
        decimal Amount  signed
        string? Comment
        string? ImportKey  unique
        DateTimeOffset CreatedAtUtc
        uint Version
    }
    class SpendingLimit {
        SpendingLimitId Id
        string Name
        LimitPeriod Period
        AmountHistory Amounts
        CategoryId[] CategoryIds
        int SortOrder
        uint Version
    }
    class BudgetSettings {
        BudgetSettingsId Id  singleton
        AmountHistory MonthlyLimits
        decimal SavingsGoal
        DateOnly LimitsFrom
        uint Version
    }
    Expense --> Category : CategoryId
    PlannedExpense --> Category : CategoryId
    SpendingLimit --> Category : CategoryIds (no FK)
```

| Concept | Meaning | In the old sheet |
| --- | --- | --- |
| `Expense` | Money spent on one day for one purpose. | a row of «Расходы» |
| `Expense.OutsideLimits` | «Не в лимиты»: a deliberate one-off spend above the limits. Counts in the month's totals, but in no limit, not in the monthly limit and not in the carry-over ([Expenses design decisions](expenses.md#overspend-carries-over-like-the-sheet-computed-on-read-from-a-start-day)). | none (the sheet had no such mark) |
| `PlannedExpense` | An expense expected in a month but not made yet: name, category, payer, amount. Counts toward its limits in the forecast; recorded as a real expense when paid ([Expenses design decisions](expenses.md#planned-expenses-are-their-own-table-and-are-recorded-into-real-expenses)). | «План / Факт / Прогноз» in «Сводка» |
| `Income` | Money one person received. No categories. | a row of «Доходы» |
| `SavingsMovement` | Money put into the savings jar («Копилка», card *8140) or taken out of it. The amount is signed: plus is a deposit, minus a withdrawal ([Expenses design decisions](expenses.md#the-savings-jar-is-a-log-of-signed-movements-the-balance-is-never-stored)). | a row of «Копилка» |
| `SavingsDirection` | `Deposit` or `Withdrawal`, derived from the sign; not stored. | the colour of the row |
| `Category` | What an expense was for. Data, not an enum: the family renames, adds and merges categories. | «Справочник», column B |
| `Payer` | Whom an expense is booked to: `Vitaliy`, `Maria`, or `Shared` for household spending (groceries, home). | «Кто» in «Расходы» |
| `Person` | `Vitaliy` or `Maria`; who received an income or moved money in the jar. | «Кто» in «Доходы» and «Копилка» |
| `PaymentMethod` | `Card` or `Cash`. | «Оплата» |
| `SpendingLimit` | How much may be spent on a named set of categories in a month or a quarter. Limits may overlap: one category can count towards several limits ([Expenses design decisions](expenses.md#spending-limits-are-named-overlapping-sets-of-categories-stored-in-the-module)). | a row of «Бюджет» |
| `LimitPeriod` | `Month` or `Quarter`: the calendar month or calendar quarter a limit covers. | monthly and quarterly limits in «Бюджет» |
| `BudgetSettings` | The one row of budget numbers not tied to categories: `MonthlyLimits` on all expenses of a month (by month, `0` means none in that month), the `SavingsGoal` for the jar (`0` means none), and `LimitsFrom`, the day limits start carrying overspend. | the overall limit, the jar goal and «Справочник!H2» of the sheet |
| `AmountHistory` | A value object of steps `{ from, amount }`, oldest first: the amount of a period is the amount of the last step that starts on or before the period's first day (`Domain/Budget/Amounts/`, [Expenses design decisions](expenses.md#limit-amounts-are-kept-by-the-period-they-start-in-so-a-change-never-rewrites-the-past)). | none (the sheet had one amount per limit) |
| `LimitCarryOver` | The sheet's carry-over formula as a pure function (`Domain/Budget/`). | «Перенос с прошлого мес.» in «Бюджет» |
| `MonthSummary` | A read model, never stored: one month's incomes, expenses, result, jar, limit usage with carry-over and the forecast ([Expenses design decisions](expenses.md#the-month-summary-is-computed-on-every-read-no-totals-are-stored)). | «Сводка» and «Бюджет» |
| `Version` | The row version, PostgreSQL `xmin`; changes on every save ([ADR-0019](../adr/0019-row-version-via-xmin-for-edits.md)). | none |

Rules (in `Expenses.Domain`, tested in `tests/UnitTests/Expenses`):

- An amount is hryvnias with kopecks: greater than zero, at most 10 000 000, at most two digits after the point.
  Stored as `numeric(12,2)`, never as a floating-point number.
- A savings amount follows the same rules for its absolute value, may be negative, and is never zero
  (`expenses.amount_zero`).
- The jar's balance is never stored: it is the sum of all movements, and a month's balances are sums up to its
  bounds. The balance may go below zero; the sheet allowed it too.
- A date is a calendar day (`date`), between 2000-01-01 and 2100-12-31. Months are calendar months.
- A comment is trimmed, at most 500 characters; an empty comment is stored as `null`.
- An edit replaces date, person or payer, category, amount, payment method, comment and (for an expense)
  `OutsideLimits` with the same checks as a create; the import key and creation time stay. `outsideLimits` is
  optional in the request and `false` when left out. A delete removes the row for good.
- Bank card numbers (`*6414`) are not modelled; they stay in the comment as they were in the sheet. Accounts and
  balances per card can come later as their own concept.
- Personal spending categories («Личные учасник Б», «Личные учасник А») are ordinary categories, as in the sheet. `Payer`
  says whose money it was, the category says what it was for.

Budget rules (`Domain/Budget/`):

- A spending limit has a name (trimmed, 1–100 characters), a period, an amount greater than zero with the usual money
  rules, and at least one category, each once. The categories must exist (`404` `expenses.category_not_found`);
  they are a `uuid[]` of the same schema without a foreign key, checked on create and edit.
- Limits may overlap. The seeded «Другое» counts ten categories, including «Кафе…», «Уходовые средства и косметика»
  and «Зоотовары», which also have limits of their own, exactly as in the sheet. A limit's spending is the sum of
  the expenses in its categories over its period, whoever paid.
- A `Month` limit covers the calendar month; a `Quarter` limit covers the calendar quarter that holds the month
  (January–March, April–June, …). Expenses marked `OutsideLimits` never count in a limit.
- A new limit goes to the end of the list (`SortOrder` of the last plus 10); an edit keeps its place.
- Amounts are steps (`AmountHistory`). A new limit, and every amount as migrated, has one step from 2000-01-01, so it
  applies to every period. An edit sets the amount from the period that holds `amountFrom` (any day in 2000–2100,
  moved to the start of its month, or quarter for a quarterly limit; left out: the period that holds today in Kyiv;
  `expenses.amount_from_out_of_range` otherwise): the steps from that period on are replaced by one step, which is
  left out when the period before already has that amount. A given `amountFrom` always does this, so sending the
  current amount from the current period cancels a planned later change; without `amountFrom` an amount already in
  force in the current period changes nothing, so renaming a limit keeps a later step. Changing month ↔ quarter starts the steps again with one step from
  2000-01-01. The monthly limit works the same way by month with `monthlyLimitFrom`
  (`expenses.monthly_limit_from_out_of_range`).
- The monthly limit and the savings goal are amounts from 0 (0 means none) with the usual money rules
  (`expenses.budget_settings_invalid`). `LimitsFrom` is a day in 2000–2100 (`expenses.limits_from_out_of_range`),
  seeded 2026-11-01 like the sheet. There is exactly one settings row, created by the `Budget` migration.

Carry-over rules (`LimitCarryOver`, [Expenses design decisions](expenses.md#overspend-carries-over-like-the-sheet-computed-on-read-from-a-start-day)), exactly as
the sheet's «Перенос с прошлого мес.»:

- Periods are walked from the first counted one up to the period asked about: for a monthly limit the first month
  that starts on or after `LimitsFrom`, for a quarterly one the quarter that holds `LimitsFrom`. Earlier periods
  carry nothing, and their `carriedIn` and `carriesOut` are 0.
- `carry(first) = 0`, `carry(k+1) = max(0, carry(k) + spent(k) − amount(k))`, where `amount(k)` is the amount of
  period `k` itself ([Expenses design decisions](expenses.md#limit-amounts-are-kept-by-the-period-they-start-in-so-a-change-never-rewrites-the-past)); a period whose amount is 0 (the
  monthly limit off from some month) has no limit, so the carry is 0 after it. Unspent money never carries forward;
  it only pays off earlier overspend.
- For the period asked about (with its own amount): `carriedIn = carry`, `left = amount − spent − carriedIn`,
  `percent = round((spent + carriedIn) / amount × 100)`, `carriesOut = max(0, spent + carriedIn − amount)`, and
  `perDay` is computed from this `left`.
- `spent` never includes expenses marked `OutsideLimits`.
- The monthly limit on all expenses carries the same way over months, with every expense the limits count; with no
  monthly limit both figures are 0.

Planned expense rules (`Domain/Planning/`, [Expenses design decisions](expenses.md#planned-expenses-are-their-own-table-and-are-recorded-into-real-expenses)):

- A plan belongs to a month (stored as its first day; `expenses.planned_month_invalid` otherwise), has a name
  (trimmed, 1–100 characters, `expenses.planned_name_required`, `expenses.planned_name_too_long`), an existing
  category, a payer and an amount with the usual money rules. It has no «outside the limits» flag.
- Recording a plan creates an expense with the plan's payer, category and amount on the given date and payment
  method (counted in the limits), and deletes the plan in the same save.
- Plans never change the carry-over; they only show in the forecast.

Summary rules (`Features/Summary/`), as in «Сводка»:

- Incomes are summed by person, expenses by payer, both over the calendar month.
- `result` = incomes − expenses − the jar's net movement of the month (deposits minus withdrawals), so money put
  aside lowers the result and money taken out raises it.
- `savingsNet` is the month's net movement, `savingsBalance` the jar at the end of the month, `savingsGoal` the
  target from the settings.
- `monthlyLimit` is the settings' monthly limit of that month; `daysLeft` counts the days to the end of the month including today, and is
  `null` for any month but the current one.
- `expenses`, `expensesByPayer`, `topCategories` and `result` count every expense, those marked `OutsideLimits`
  included; `outsideLimitsCount` and `outsideLimitsAmount` say how many of them the month has and their sum (the web
  shows them only when there are any).
- `carriedIn` and `carriesOut` are the monthly limit's carry-over (see above).
- Every limit gets a usage row: its period (`from`, `to`, both included), the amount of that period, spent, `carriedIn`, left (negative
  when overspent), percent (rounded), `perDay`, what may still be spent per day until the period ends (left divided
  by the days left including today, never below 0; `null` when the period is not running now), `carriesOut`, and
  `planned`, the planned expenses of its categories in the months of its period.
- `forecast`: `planned` (the month's planned expenses), `expectedExpenses` = expenses + planned, `expectedResult` =
  incomes − expectedExpenses − savingsNet, `expectedTotalLeft` = monthlyLimit − (expenses the limits count + planned)
  − carriedIn, or 0 when there is no monthly limit.
- "Today" is the date in `Europe/Kyiv`, so the per-day figures change at local midnight.
- The top five categories of the month by amount.
- Nothing is stored: every request sums the entries in SQL. The carry-over reads one grouped sum per category and
  month from the quarter that holds `LimitsFrom` up to the end of the month's quarter, then walks the periods in
  memory. The figures were checked against the sheet for November 2026, the first counted month (carry 0).

## Use cases

| Area | Commands | Queries |
| --- | --- | --- |
| `Features/Expenses` | `CreateExpense`, `UpdateExpense`, `DeleteExpense` | `ListExpenses` |
| `Features/Incomes` | `CreateIncome`, `UpdateIncome`, `DeleteIncome` | `ListIncomes` |
| `Features/Savings` | `CreateSavingsMovement`, `UpdateSavingsMovement`, `DeleteSavingsMovement` | `ListSavingsMovements`, `ListSavingsMonths` |
| `Features/Categories` | | `ListCategories` |
| `Features/Budget` | `CreateSpendingLimit`, `UpdateSpendingLimit`, `DeleteSpendingLimit`, `UpdateBudgetSettings` | `GetBudget` |
| `Features/Planned` | `CreatePlannedExpense`, `UpdatePlannedExpense`, `DeletePlannedExpense`, `RecordPlannedExpense` | `ListPlannedExpenses` |
| `Features/Summary` | | `GetMonthSummary` (its response records in `Summary/Report/`; the per-limit, carry and forecast arithmetic in `SummaryFigures`, unit-tested with a fixed day) |
| `Features/Imports` | `ImportSheet` | |

- `ListExpenses` takes either `year` and `month`, or `from` and `to` (dates, both included, at most 366 days, within
  2000–2100); any other combination answers `400`. The total is the sum of the whole filtered period.
- **Creates** take an `Idempotency-Key` ([ADR-0007](../adr/0007-idempotency-key-for-creates.md)). The key,
  the kind (`expense`, `income`, `savings`, `limit`, `planned`), a SHA-256 fingerprint of the data and the new id are saved in
  `create_requests` in the same transaction as the row (`Application/Idempotency/`). The same key with the same data
  returns the first id; with other data, or for another kind, it answers `409` `expenses.idempotency_key_reused`; a
  racing copy hits the primary key and is answered like a repeat. One table serves all kinds, instead of a key
  column on each.
- **Edits** carry the version the person started from; a mismatch, or a row changed between reading and saving,
  answers `409` `expenses.changed_meanwhile` ([ADR-0019](../adr/0019-row-version-via-xmin-for-edits.md)).
- An unknown id answers `404` (`expenses.expense_not_found`, `expenses.income_not_found`,
  `expenses.savings_movement_not_found`, `expenses.limit_not_found`, `expenses.planned_expense_not_found`); an unknown category `404`
  `expenses.category_not_found`.
- Edits of a spending limit and of the budget settings carry their version in `If-Match` like the entries; a limit
  delete needs none. The same holds for planned expenses; recording one also needs the plan's version in `If-Match`
  and takes no `Idempotency-Key` (a repeat finds the plan gone: `404`).

## Layers

| Project | What is there |
| --- | --- |
| `Expenses.Domain` | `Budget/` (`SpendingLimit`, `LimitPeriod`, `BudgetSettings`, `LimitCarryOver`, errors; `Amounts/` with `AmountHistory` and `AmountStep`), `Planning/` (`PlannedExpense`, errors), `Categories/` (`Category`, errors), `Entries/` (`Expense`, `Income`, `PaymentMethod`, shared rules and errors), `Parties/` (`Payer`, `Person`), `Savings/` (`SavingsMovement`, `SavingsDirection`). No EF Core, no ASP.NET Core. |
| `Expenses.Application` | `IExpensesDbContext` (the unit of work), `Idempotency/` (`CreateRequest` and the repeat rules), `BudgetCategories` (checks that a limit's categories exist), `HouseholdCalendar` (today in Kyiv), and one folder per use case under `Features/` (table above). `Imports/SheetFormat/` reads the sheet's cells and makes import keys. |
| `Expenses.Infrastructure` | `ExpensesDbContext` (schema `expenses`); entity configurations in `Persistence/Entries/` (expenses, incomes, savings movements, planned expenses, create requests) and `Persistence/Reference/` (categories, spending limits, budget settings, with `CategorySeed` and `BudgetSeed`, and `AmountHistoryColumn`, the `jsonb` converter and comparer of the amount steps); migrations in `Persistence/Migrations/`; the development initializer that applies them. |
| `Expenses.Api` | `ExpensesModule` (`AddExpensesModule`, `MapExpensesModule`), endpoints in `Endpoints/Expenses/`, `Endpoints/Incomes/`, `Endpoints/Savings/`, `Endpoints/Budget/Overview/` (budget, settings, month summary), `Endpoints/Budget/Limits/`, `Endpoints/Planned/Plans/` (planned expense CRUD) and `Endpoints/Planned/Recording/`, the operator import in `Endpoints/Import/`, and `EntryVersionHeader` (reads `If-Match`). |
| `Expenses.Contracts` | Empty: no other module uses Expenses yet. |

## Database

Schema `expenses`, migration history in `expenses.__ef_migrations_history`. Migrations: `Initial`, `Savings`, `Budget`, `ForecastAndCarryOver`, `LimitSortOrderUnique`, `LimitAmountsByMonth` (each amount became one step from 2000-01-01; expand only: `amount` / `monthly_limit` stay, unmapped, with `default 0`, and the new columns keep `default '[]'`, read as "no limit", so the previous release keeps working; `Down` restores the amount in force in the current month; a follow-up migration drops the old columns after the release, SDD 006 EN-002).

| Table | Columns | Indexes and keys |
| --- | --- | --- |
| `categories` | `id`, `name` (100), `sort_order` | `ux_categories_name` unique; 14 rows inserted by the `Initial` migration |
| `expenses` | `id`, `date`, `payer` (text enum), `category_id`, `amount` numeric(12,2), `payment_method` (text enum), `comment` (500), `outside_limits` bool not null default false, `import_key` (100), `created_at_utc` | `fk_expenses_categories` (restrict), `ix_expenses_date`, `ix_expenses_category_id`, `ux_expenses_import_key` unique where not null |
| `incomes` | `id`, `date`, `person` (text enum), `amount` numeric(12,2), `comment` (500), `import_key` (100), `created_at_utc` | `ix_incomes_date`, `ux_incomes_import_key` unique where not null |
| `savings_movements` | `id`, `date`, `person` (text enum), `amount` numeric(12,2), signed, `comment` (500), `import_key` (100), `created_at_utc` | `ix_savings_movements_date`, `ux_savings_movements_import_key` unique where not null |
| `create_requests` | `key` (100), `kind` (20), `fingerprint` (64, hex SHA-256), `entity_id`, `created_at_utc` | primary key `key` |
| `spending_limits` | `id`, `name` (100), `period` (text enum, 20), `amounts` jsonb not null (`[{"from":"2000-01-01","amount":15000.00}, …]`, oldest first, read with the row, never queried), `category_ids` uuid[], `sort_order` | primary key `id`; `ux_spending_limits_sort_order` unique (the race guard of the list order: two limits added at once cannot share a place, the second answers `409` `expenses.limit_added_meanwhile`); no foreign key on `category_ids` (an array, checked in the handlers); 7 rows inserted by the `Budget` migration |
| `budget_settings` | `id`, `monthly_limits` jsonb not null (steps as in `amounts`), `savings_goal` numeric(12,2), `limits_from` date not null default 2026-11-01 | primary key `id`; one row, inserted by the `Budget` migration; without it `getBudget` and `updateBudgetSettings` both answer `404` `expenses.budget_settings_not_found` (the summary reads the numbers as 0) |
| `planned_expenses` | `id`, `month` date (first day), `name` (100), `category_id`, `payer` (text enum), `amount` numeric(12,2), `created_at_utc` | `fk_planned_expenses_categories` (restrict), `ix_planned_expenses_month`, `ix_planned_expenses_category_id` |

Enums are stored as their names (`Shared`, `Card`, `Quarter`) so the data reads without the code. Ids are UUID v7
(the seeded limits and the settings row have fixed ids), typed in the code (`ExpenseId`, `CategoryId` …) and stored as
plain `uuid` ([ADR-0050](../adr/0050-typed-ids-for-every-entity.md)). `Version` on expenses, incomes, savings movements, planned
expenses, spending limits and budget settings is PostgreSQL's system column `xmin`, mapped as the row version: it has no column of its
own and costs no storage.

The `Budget` migration seeds the limits of the old «Бюджет» sheet with plain SQL (EF seed data cannot hold the array
column without reporting a model change on every build; the values are also in `BudgetSeed`):

| Limit | Period | Amount | Categories |
| --- | --- | --- | --- |
| Еда и быт | month | 15 000 | Продукты, Быт |
| Личные учасник Б | month | 7 000 | Личные учасник Б |
| Личные учасник А | month | 13 000 | Личные учасник А |
| Кафе, доставка, развлечения | month | 3 000 | Кафе, доставка, развлечения |
| Уход и косметика | quarter | 3 000 | Уходовые средства и косметика |
| Зоотовары | quarter | 2 500 | Зоотовары |
| Другое | month | 15 000 | Коммуналка, Кафе…, Здоровье, Одежда, Ремонт, Подарки, Уходовые средства и косметика, Зоотовары, Мебель и техника, Сдаваемая квартира |

and the settings: monthly limit 50 000, savings goal 100 000. Later changes are made on the «Настройки» page.

## HTTP API

All under `/api/expenses`, tag `Expenses`. Reads and writes need a signed-in member
([ADR-0037](../adr/0037-google-sign-in-with-server-sessions.md)). Every write uses the `PublicWrite` rate limit (60
requests a minute per client address in `appsettings.json`) and can answer `429`.

| Operation | Route | Notes |
| --- | --- | --- |
| `listExpenses` | `GET /api/expenses?year&month&categoryId&payer&page&pageSize` or `GET /api/expenses?from&to&…` | One month, or a period `from`–`to` (both included, at most 366 days). Newest first; `totalAmount` is the sum of the whole filtered period, not of the page. Each item has its `version`. |
| `createExpense` | `POST /api/expenses` | Body `{ date, payer, categoryId, amount, paymentMethod, comment, outsideLimits? }`, header `Idempotency-Key`. `201` with `{ id }` and `Location`. |
| `updateExpense` | `PUT /api/expenses/{id}` | Header `If-Match: <version>`. `204`. |
| `deleteExpense` | `DELETE /api/expenses/{id}` | `204`. |
| `listIncomes` | `GET /api/expenses/incomes?year&month&person&page&pageSize` | Same shape as expenses. |
| `createIncome`, `updateIncome`, `deleteIncome` | `POST /api/expenses/incomes`, `PUT` and `DELETE /api/expenses/incomes/{id}` | As for expenses. |
| `listSavingsMovements` | `GET /api/expenses/savings?year&month&page&pageSize` | One month's movements, newest first, with `direction`, the month's `deposits` and `withdrawals` (both positive), `balanceAtStart`, `balanceAtEnd` and `currentBalance`. |
| `listSavingsMonths` | `GET /api/expenses/savings/months` | `currentBalance` and every month with movements, newest first: deposits, withdrawals and closing balance. |
| `createSavingsMovement`, `updateSavingsMovement`, `deleteSavingsMovement` | `POST /api/expenses/savings`, `PUT` and `DELETE /api/expenses/savings/{id}` | As for expenses; `amount` is signed and not zero. |
| `listExpenseCategories` | `GET /api/expenses/categories` | In `sortOrder`. |
| `getBudget` | `GET /api/expenses/budget` | The settings' `version`, `monthlyLimit` (of the current month) with `monthlyLimits` (its steps `{ from, amount }`, oldest first), `savingsGoal`, `limitsFrom`, and every limit in order with its `version`, `period`, `amount` (of the current period), `amounts` (steps) and `categoryIds`; `404` `expenses.budget_settings_not_found` when the settings row is missing. |
| `updateBudgetSettings` | `PUT /api/expenses/budget/settings` | Body `{ monthlyLimit, savingsGoal, limitsFrom?, monthlyLimitFrom? }` (`limitsFrom` left out: unchanged; `monthlyLimitFrom` left out: the current month), header `If-Match: <version>`. `204`. |
| `createSpendingLimit` | `POST /api/expenses/budget/limits` | Body `{ name, period, amount, categoryIds, amountFrom? }` (`amountFrom` ignored: a new limit has one step from 2000-01-01), header `Idempotency-Key`. `201` with `{ id }`. |
| `updateSpendingLimit` | `PUT /api/expenses/budget/limits/{id}` | Same body; `amountFrom` is a day of the first period the amount applies to (left out: the current one). Header `If-Match: <version>`. `204`. |
| `deleteSpendingLimit` | `DELETE /api/expenses/budget/limits/{id}` | `204`; the expenses stay. |
| `getMonthSummary` | `GET /api/expenses/summary?year&month` | The month's `MonthSummary`: `incomes` and `incomesByPerson`, `expenses` and `expensesByPayer`, `outsideLimitsCount`, `outsideLimitsAmount`, `monthlyLimit`, `carriedIn`, `carriesOut`, `daysLeft`, `result`, `savingsNet`, `savingsBalance`, `savingsGoal`, `limits` (usage per limit with `carriedIn`, `carriesOut`, `planned`), `topCategories` and `forecast` (`planned`, `expectedExpenses`, `expectedResult`, `expectedTotalLeft`). See the summary rules above. |
| `listPlannedExpenses` | `GET /api/expenses/planned?year&month` | `{ items, totalAmount }`, items by name: `id`, `version`, `year`, `month`, `name`, `categoryId`, `categoryName`, `payer`, `amount`. Not paged. |
| `createPlannedExpense` | `POST /api/expenses/planned` | Body `{ year, month, name, categoryId, payer, amount }`, header `Idempotency-Key`. `201` with `{ id }`. |
| `updatePlannedExpense` | `PUT /api/expenses/planned/{id}` | Same body, header `If-Match: <version>`. `204`. |
| `deletePlannedExpense` | `DELETE /api/expenses/planned/{id}` | `204`. |
| `recordPlannedExpense` | `POST /api/expenses/planned/{id}/record` | Body `{ date, paymentMethod, comment }`, header `If-Match: <version>` of the plan. `201` with the new expense's `{ id }` and its `Location`; the plan is gone. |
| (hidden) | `POST /api/expenses/imports/sheet` | The sheet import below. Not in the OpenAPI document. |

`pageSize` is 1–100 (default 50), `month` 1–12, `year` 2000–2100, `period` `Month` or `Quarter`. `If-Match` takes the item's `version` as is,
quoted or not (`W/` is ignored); without it an edit answers `400`.

## The one-time import from the sheet

The endpoint takes the tabs exactly as the Google Sheets API returns them (`values` of `Расходы!A1:F`,
`Доходы!A1:D` and, optionally, `Копилка!A1:D`: rows of cell text, header first):

```json
{ "expenseRows": [["Дата","Кто","Категория","Сумма, грн","Оплата","Комментарий"], ["01.10.2026","Мария","Личные Маша","2,424.00","Карта","…"]],
  "incomeRows":  [["Дата","Кто","Сумма, грн","Комментарий"], ["06.10.2026","Мария","25,025.00","…"]],
  "savingsRows": [["Дата","Кто","Сумма, грн (+ отложили, − взяли)","Комментарий"], ["12.10.2026","Виталий","-111.10","…"]] }
```

How it reads the sheet:

- The header must match, so a moved column cannot load amounts as dates. In the «Копилка» header a hyphen may stand
  for the typographic minus.
- Dates `dd.MM.yyyy`; amounts `2,424.00` (comma for thousands, point for kopecks; any other format is rejected);
  savings amounts may start with `-`, `−` or `+`; «учасник Б» / «учасник А» (or «учасник А») / «Общее»; «Карта» /
  «Наличные»; categories by name, case-insensitive.
- Empty rows are skipped. Any unreadable cell, unknown category or broken rule stops the whole import, and the
  answer lists every problem with its sheet row number (`400`, code `expenses.import_invalid_rows`).
- Each row gets an import key (`sheet:expense:…`, `sheet:income:…`, `sheet:savings:…`): a hash of its values plus
  its occurrence among identical rows (the sheet has real duplicates, such as two equal water bills on one day).
  Rows whose key is already stored are skipped, so the import can run again safely, and a row added to the sheet
  later is picked up by the next run.
- The answer reports rows added and skipped per tab and the sums per month (expenses, incomes and the net savings
  movement), to compare with the sheet's own totals.

How the production data is loaded (expenses and incomes first, «Копилка» later the same way): the rows are
made by the import locally and moved to production as a SQL script, so no import key is ever set in production.

1. Run the API locally against a local database (`dotnet user-secrets` for `ConnectionStrings:Database` and
   `Expenses:Import:Key`). Read the tabs with the Sheets API (read-only) and send them to
   `POST /api/expenses/imports/sheet` with the header `X-Import-Key: <the value>`.
2. Compare the reported months with the sheet («Баланс по месяцам», the «Копилка» totals).
3. Dump the imported tables as inserts that skip rows already present, for example
   `pg_dump --data-only --inserts --on-conflict-do-nothing --table=expenses.savings_movements` (and
   `expenses.expenses`, `expenses.incomes` for the first load). The dump stays outside the repository.
4. Run the script against the production database in DBeaver. `ON CONFLICT DO NOTHING` together with the unique
   import keys makes a second run, or a row already imported, change nothing.

The production `Expenses__Import__Key` stays unset, so the endpoint answers 404 there. Should the import ever run
against production directly, set it for that run only and delete it afterwards.

## Pages

The sheet's tabs become pages of the Expenses section of the web app; each later page arrives with its own use cases
and model changes.

| Sheet tab | Page | Status |
| --- | --- | --- |
| Расходы | Расходы | list by month, filters by category and payer; add, edit, delete |
| Доходы | Доходы | list by month, filter by person; add, edit, delete |
| Копилка | Копилка | movements by month with balances, months overview; add, edit, delete |
| Сводка | the home page summaries (a switcher between sections) | the month's incomes, expenses, result, jar, limit usage with carry-over and the forecast (`getMonthSummary`) |
| Бюджет | Настройки | spending limits (add, edit, delete), the savings goal and the limits start day (`getBudget` and the budget writes); overspend carries into the next period like the sheet |
| «План / Факт / Прогноз» of Сводка | Прогноз | planned expenses by month; add, edit, delete, record as an expense |
| План | План | planned |
| Платежи | Платежи | planned (recurring mandatory payments) |
| Баланс по месяцам | По месяцам | planned |
| Справочник | Категории | planned (managing categories) |

## Design decisions

Choices that shape only this part of the system. Decisions that cross modules or are hard to reverse are
[architecture decision records](../adr/README.md).

### The Google Sheet is imported once through a keyed, idempotent command

*Decided 2026-11-26; was ADR-0017 before the ADR log was trimmed on 2026-12-01.*

About 250 expenses and 20 incomes from October 2026 live in the Google Sheet. They must reach the production database
once and exactly, without a person typing them again and without putting the family's financial data into the
repository. The database password lives only in the App Service and in a GitHub secret.

**Options weighed:**

- A. An `ImportSheet` command that reads the tabs as the Sheets API returns them, with an import key per row under a unique index; a hidden endpoint enabled only while a key is set (chosen): an extra endpoint while the sheet lives
- B. Export to CSV, commit a seed migration: financial data in git history forever
- C. Type the entries in on the site: typing mistakes
- D. A SQL script written by hand: no tests of the conversion

**Decision:**

- `ImportSheet` reads both tabs as rows of cell text (header first), checks every cell and stores all rows or none.
- Every row gets an import key (a hash of its values plus its position among identical rows) under a unique index; a
  repeat skips what is stored; a racing repeat ends in 409.
- `POST /api/expenses/imports/sheet`, hidden from OpenAPI, enabled only while the App Service setting
  `Expenses__Import__Key` is set, compared in constant time with the `X-Import-Key` header, rate limited.
- In practice the import runs against a local API and database; the stored rows are dumped with
  `pg_dump --data-only --inserts --on-conflict-do-nothing` and the script is run against production in DBeaver, so the
  production key stays unset. The «Копилка» tab is an optional third tab of the same endpoint.

**Consequences:**

- **Better:** the data never passes through git; the conversion is tested; the same command can catch up rows added
  to the sheet while both are in use.
- **Worse / accepted cost:** one more endpoint and an `Imports/` folder until the sheet is retired; then both can be
  removed in one change, and the import keys stay as a record of origin.

**Revisit when:**

- The sheet is retired: remove the endpoint.

### The savings jar is a log of signed movements; the balance is never stored

*Decided 2026-11-26; was ADR-0021 before the ADR log was trimmed on 2026-12-01.*

The sheet's «Копилка» tab tracks money put aside on one card: each row has a date, a person, an amount with a sign
(plus put in, minus taken out) and a comment; the sheet sums them into a balance and monthly totals. It is the next tab
to move after expenses and incomes. Volume: a few movements a month.

**Options weighed:**

- A. `SavingsMovement` with a signed amount; balance and totals summed in SQL on read (chosen): reads sum the whole table
- B. Movements plus a stored running balance: balance drifts after an edit of an old row
- C. Two tables, deposits and withdrawals: double code for one idea
- D. Monthly snapshots: a job to keep snapshots right

**Decision:**

- The jar belongs to the Expenses module: `SavingsMovement`, its own aggregate in `Domain/Savings/`, table
  `expenses.savings_movements`.
- The amount is signed as in the sheet; zero is refused. `SavingsDirection` is derived from the sign and never stored.
  Otherwise the rules of expenses and incomes apply (date range, kopecks, maximum, comment).
- The current balance, a month's opening and closing balance and the monthly deposits and withdrawals are sums in SQL.
- Creates, edits and deletes follow the module's other entries: `Idempotency-Key`, row version, import keys for rows
  from the sheet.

**Consequences:**

- **Better:** no stored balance can drift.
- **Worse / accepted cost:** each read sums the whole table; at a few rows a month that stays small for years. A
  monthly snapshot table can be added behind the same API if it ever does not.
- A second jar or account would need an account id on the movement: a later decision.

**Revisit when:**

- The jar table passes about 10 000 rows or the summary query shows up in PERF1; or a second jar is needed.

### Spending limits are named, overlapping sets of categories stored in the module

*Decided 2026-11-26; was ADR-0022 before the ADR log was trimmed on 2026-12-01.*

The sheet's «Бюджет» tab sets how much may be spent, and «Сводка» compares it with what was spent. Its limits do not
map one to one onto categories: «Еда и быт» is Продукты plus Быт; two limits («Уход и косметика», «Зоотовары») are per
quarter; «Другое» counts ten categories, three of which also have a limit of their own. The sheet also has a limit on
all expenses of a month and a goal for the savings jar. The family wants to change these numbers on the site.

**Options weighed:**

- A. `SpendingLimit` aggregate: name, period (`Month`/`Quarter`), amount, a set of category ids; limits may overlap (chosen): an array without a foreign key
- B. A limit column on `Category`
- C. A budget per month copied forward: a copy job and 12× the rows
- D. A join table limit ↔ category: one more table for a set that is always read whole

**Decision:**

- The budget is in `Expenses/Domain/Budget/`. `SpendingLimit`: a name, a `LimitPeriod` (calendar `Month` or
  `Quarter`), a positive amount and a set of at least one category id, each once. A category may count towards any
  number of limits. Spent = the expenses in its categories over its period, whoever paid.
- The category ids are a `uuid[]` column of `expenses.spending_limits`, read as a set, never joined on; handlers check
  every id is a stored category on create and edit. Categories cannot be deleted today; when they can, the delete must
  handle the limits that name them.
- `BudgetSettings` is a singleton row with the monthly limit on all expenses and the savings goal (`0` = none).
- Writes follow the module: `Idempotency-Key` on create, `xmin` in `If-Match` on edits, the `PublicWrite` rate limit.
- The `Budget` migration seeds the sheet's limits and settings with SQL (EF seed data cannot hold the array without a
  model change on every build).

**Consequences:**

- **Better:** every limit of the sheet is expressed without special cases; new combinations need no code.
- **Worse / accepted cost:** the array can name a category that no longer exists; the write check and the absence of
  category deletes keep it consistent for now.
- **Changed later:** overspend carries over ([Expenses design decisions](expenses.md#overspend-carries-over-like-the-sheet-computed-on-read-from-a-start-day)); amounts are kept by
  month ([Expenses design decisions](expenses.md#limit-amounts-are-kept-by-the-period-they-start-in-so-a-change-never-rewrites-the-past)).

**Revisit when:**

- Categories become deletable (then the delete updates the limits), or a limit needs more than a month or quarter.

### The month summary is computed on every read; no totals are stored

*Decided 2026-11-26; was ADR-0023 before the ADR log was trimmed on 2026-12-01.*

The sheet's «Сводка» tab shows a month at a glance: incomes by person, expenses by payer, the result after the savings
jar, the jar's balance and goal, each limit with what is left and the per-day allowance, the top categories. The home
page needs the same. Every figure depends on expenses, incomes and jar movements of the month (and the quarter for
quarterly limits), which can be added, edited or deleted at any time. Volume: about 100 expenses a month.

**Options weighed:**

- A. Compute on read: grouped sums in SQL, limit usage and top-5 in memory (chosen): cost grows with data
- B. Stored monthly totals updated on each write: drift after a missed path
- C. A cached summary invalidated on writes: cache rules; free tier has 1 GB RAM
- D. A materialised view refreshed by the tick: stale figures

**Decision:**

- `GetMonthSummary` (`GET /api/expenses/summary?year&month`) computes on every request; nothing is stored or cached.
- `result` = incomes − expenses − the jar's net movement of the month, as in the sheet.
- A monthly limit is measured over the month, a quarterly one over the calendar quarter that holds the month.
- "Today" (days left, per-day allowance) is the current date in `Europe/Kyiv` from the injected `TimeProvider`; the
  per-day allowance is `null` for a period that is not running now.
- The result was compared with the sheet for November 2026.

**Consequences:**

- **Better:** the summary can never disagree with the entries.
- **Worse / accepted cost:** each request runs several grouped queries; the jar balance sums the whole jar table.
  Measure before storing totals ([quality targets, notes](../architecture/quality-targets.md#notes)).
- The answer depends on the day it is asked; tests set the day through a fake `TimeProvider`.

**Revisit when:**

- The summary's P95 exceeds 0.4 s in measurements; then add monthly totals behind the same endpoint.

### Overspend carries over like the sheet, computed on read from a start day

*Decided 2026-11-26; was ADR-0030 before the ADR log was trimmed on 2026-12-01.*

The old «Бюджет» sheet does not forget overspend: its column «Перенос с прошлого мес.» takes what a limit went over in
one month from the next month, starting at the day in «Справочник!H2» (2026-11-01). The site measured every period on
its own ([Expenses design decisions](expenses.md#spending-limits-are-named-overlapping-sets-of-categories-stored-in-the-module) said overspend is not carried), so a big month looked fine
again on the first of the next one. The family also makes rare, deliberate one-off spends (a fridge, a trip) that
should show in the month's totals but not eat the limits or roll into later months.

**Options weighed:**

- A. Walk the sheet's carry formula in memory over one grouped query since `LimitsFrom`; an `OutsideLimits` flag on expenses (chosen): read grows with time
- B. Store the carry per limit and month, updated on writes: every edit of an old month must recompute later rows
- C. No carry (keep Expenses design decisions): overspend forgotten each month

**Decision:**

- Carry follows the sheet exactly: from the first counted period, `carry(next) = max(0, carry + spent − limit)`. For the
  asked period: `carriedIn` = carry, `left = amount − spent − carriedIn`, `percent = round((spent + carriedIn) / amount × 100)`,
  `carriesOut = max(0, spent + carriedIn − amount)`. Unspent money never carries forward.
- Monthly limits step by month, quarterly by quarter. The first counted period is the first month starting on or after
  `BudgetSettings.LimitsFrom` (or the quarter holding it); earlier periods carry nothing.
- The monthly limit on all expenses («ИТОГО») carries the same way.
- `LimitsFrom` is a column of the settings row, seeded with 2026-11-01, editable through `PUT /api/expenses/budget/settings`.
- An expense can be marked `OutsideLimits` («Не в лимиты»): it counts in the month's totals, by payer, in top categories
  and the result, but in no limit and no carry; the summary reports their count and sum.
- Nothing new is stored: one grouped query per category and month from the quarter holding `LimitsFrom`, walked by the
  pure function `LimitCarryOver` in `Domain/Budget`.

**Consequences:**

- **Better:** the site shows what the sheet showed; editing an old month updates every later carry.
- **Worse / accepted cost:** the read spans all months since `LimitsFrom` (about 14 × 12 rows a year). Moving
  `LimitsFrom` forward is the way to start over.
- **Changed later:** past periods use the amount of their own month ([Expenses design decisions](expenses.md#limit-amounts-are-kept-by-the-period-they-start-in-so-a-change-never-rewrites-the-past)).

**Revisit when:**

- The summary's P95 nears 0.4 s, or the family wants unspent money to carry forward.

### Planned expenses are their own table and are recorded into real expenses

*Decided 2026-11-26; was ADR-0031 before the ADR log was trimmed on 2026-12-01.*

The family wants to write down expenses they expect this month or later (a gift, an annual insurance) to see where the
month and its limits are heading («Прогноз»). The sheet's «План / Факт / Прогноз» block did this with loose cells. A
plan is not money spent: it must not show in the expense list or the month's totals, but it should count against its
category's limits in the forecast. When the money is spent, the plan becomes a real expense. Volume: up to 30 plans a
month.

**Options weighed:**

- A. A `PlannedExpense` aggregate and a `record` operation that creates the expense and deletes the plan in one save (chosen)
- B. A `planned` flag on `Expense`: a forgotten filter mixes plans into totals
- C. Forecast numbers typed into settings: no link to categories

**Decision:**

- `PlannedExpense` (`expenses.planned_expenses`): month (first day), name, category (foreign key), payer, amount,
  creation time, `xmin` version. No «outside limits» flag: a plan always counts toward its limits in the forecast.
- CRUD under `/api/expenses/planned`: `Idempotency-Key` on create, `If-Match` on edit, delete without a version,
  `PublicWrite` limit.
- `POST /api/expenses/planned/{id}/record` creates an expense with the plan's payer, category and amount on the given
  date and deletes the plan in the same save, guarded by the plan's version. No `Idempotency-Key`: a repeat finds the
  plan gone and answers 404, so nothing is recorded twice.
- The summary gets a `forecast` (planned, expected expenses, expected result, expected room in the monthly limit) and
  each limit a `planned` sum over its period. Plans never change the carry-over.

**Consequences:**

- **Better:** expectations and history stay apart; recording is one tap and happens once.
- **Worse / accepted cost:** a retried «record» after a lost answer gets 404 and the client reloads. Recurring plans
  (the sheet's «Платежи») are not modelled.

**Revisit when:**

- Recurring payments are wanted (built on this table).

### Limit amounts are kept by the period they start in, so a change never rewrites the past

*Decided 2026-11-27; was ADR-0062 before the ADR log was trimmed on 2026-12-01.*

[Expenses design decisions](expenses.md#overspend-carries-over-like-the-sheet-computed-on-read-from-a-start-day) carried overspend like the sheet and used the current amount of a
limit for past periods too. The family lowers limits from time to time; with one amount per limit every change
rewrote the past: closed months suddenly showed more overspend and pushed a bigger carry into the current month. The
owner asked that every month keeps its own limit.

**Options weighed:**

- A. A list of steps (amount + first day of its period) as a value object, stored as `jsonb` on the limit's row (chosen): not filterable in SQL (never needed)
- B. A child table of amounts per limit: joins for every summary
- C. Snapshot each month's amount by a job: a job on a host without jobs
- D. Keep one amount: the problem stays

**Decision:**

- A category limit and the monthly limit keep steps: an amount and the first day of the month (or quarter) it starts in.
  A period's amount is the last step starting on or before it.
- A change applies from a chosen period on and replaces later steps; without a chosen period it applies from the
  current one, and an amount already in force there changes nothing. A change of month ↔ quarter starts the history
  again.
- The carry-over walks the periods with each period's own amount; amount 0 resets the carry.
- The steps are the value object `AmountHistory` (a `readonly record struct` since
  [ADR-0051](../adr/0051-value-objects-and-checked-aggregate-roots.md)), stored as `jsonb`.
- The migration turned each existing amount into one step from 2000-01-01 and only added columns; the old single-amount
  columns were removed later (add first, remove later).

**Consequences:**

- **Better:** changing a limit no longer changes earlier months; the budget page can show earlier amounts.
- **Worse / accepted cost:** choosing a past month as the start rewrites that month and later ones (on purpose). The
  savings goal and `LimitsFrom` still have one value.

**Revisit when:**

- The savings goal needs the same history, or limits are filtered by amount in SQL.
