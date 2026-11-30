# Web architecture

```mermaid
flowchart LR
    contract["docs/contracts/openapi.json"] -->|openapi-typescript| client["src/api-client<br/>generated types + openapi-fetch"]
    client --> platform["src/platform/client/api.ts<br/>the one client instance"]
    platform --> features["src/features/*/*-api.ts<br/>React Query hooks"]
    features --> screens["Pages and components"]
    platform -->|"HTTPS, CORS"| api["API"]
```

One React single-page app built with Vite. It reaches the API only through the typed client generated from the
backend contract. Every feature is specified before it is built: the [feature specifications (SDD)](../specs/web/README.md)
hold the scenarios, the design and the tasks of each one.

## Folders

```
src/
  main.tsx        entry: router and providers
  app/
    root/         routes and providers (theme, React Query with its IndexedDB cache)
    pwa/          the update prompt (use-app-update.ts, UpdatePrompt), the top bar's offline chip (OfflineStatus) and the
                  offline sync of every main page's data (OfflineSync, offline-data.ts) (web ADR 0022)
    service-worker/ the service worker (own tsconfig) and its pure push rules (push-notification.ts) (web ADR 0021)
    theme/        palette, theme, phone and touch overrides (web ADR 0020), light/dark/system switch
                  (docs/design.md)
    shell/        frame/ the layout and header; navigation/ side menu, bottom bar with the «Ще» sheet, the list of
                  sections
  api-client/     generated/ types (never edited), client/ createApiClient, apiCall, ApiError, NetworkError, newIdempotencyKey
  platform/
    client/       the API client instance (VITE_API_URL) with the session middleware, the signed-in member and person
                  (member-api.ts, web ADR 0016), the query client with each backend module's query key prefix
                  (query-client.ts), the offline mark after a request without an answer (connectivity.ts), the interface locale
                  `uk-UA` (locale.ts)
    session/      the session token store (session.ts) and the middleware that adds the bearer token and ends the
                  session on a 401 (session-middleware.ts)
    offline/      cache/ the IndexedDB cache (query-persistence.ts) and when it is synced (offline-sync.ts); queue/
                  queued writes (queued-request.ts, queued-write-api.ts, use-queued-write.ts); status/ the network
                  state (network-status.ts, use-network-status.ts) and the «no data kept yet» notice (OfflineNotice)
                  (web ADR 0022)
  features/
    home/         Главная: the section summaries and their switcher
    status/       API and database status page
    expenses/     the «Бюджет» section, the Expenses module (below)
    shopping/     the «Покупки» section, the Shopping module (below)
    gifts/        the «Подарки» section, the Gifts module (below)
    todos/        the «Дела» section, the Todos module (below)
    notes/        the «Про нас» section, the Notes module (below)
    notifications/ the «Телеграм» service page, the Notifications module (below)
    identity/     sign-in with Google: the gate before every route, the member menu in the header (below)
```

A feature folder holds its page components, its `<area>-api.ts` with React Query hooks, and tests next to the code.
When a feature grows past six files it splits by meaning (`list/`, `editor/`, `data/`). A component stays within 150
lines and any other module within 200 ([rules](../rules/web.md#structure)); `npm run architecture:structure` checks the
folders, the file rules and the import boundaries in CI ([rules and their checks](../rules/web.md#rules-and-their-checks)).

## Routes

| Path                 | Page                                                                                                                  | Feature                  |
| -------------------- | --------------------------------------------------------------------------------------------------------------------- | ------------------------ |
| `/`                  | Главная, the dashboard                                                                                                | `home`                   |
| `/expenses`          | Бюджет › Расходы: the month's (or a period's) expenses, category and «Кто» filters, add / edit / delete               | `expenses/expense-list`  |
| `/expenses/incomes`  | Доходы: the month's incomes, «Кто» filter, add / edit / delete                                                        | `expenses/income-list`   |
| `/expenses/savings`  | Копилка: the balance now and the goal ring, the month's movements with add / edit / delete, the months                | `expenses/savings-page`  |
| `/expenses/forecast` | Прогноз: the month's planned expenses and «Запланировано», add / edit / delete, «Записать как расход»                 | `expenses/forecast-page` |
| `/expenses/settings` | Налаштування (the gear next to the tabs): monthly limit, savings goal, spending limits                                | `expenses/settings-page` |
| `/shopping`          | Покупки, Список: quick add, ⭐ Частые, groups by department, ticks, «В корзине»                                       | `shopping/list-page`     |
| `/shopping/history`  | История: bought items by month and day, «Вернуть в список», delete                                                    | `shopping/history-page`  |
| `/shopping/settings` | Настройки (the gear): departments and their order, keywords, cart hours and the frequent window                       | `shopping/settings-page` |
| `/gifts`             | Список: wanted gifts in a block per person, recipient, category and priority filters, add / edit / delete, «Подарено» | `gifts/pages`            |
| `/gifts/archive`     | Подаренные: gifted and dropped gifts, «Вернуть в список»                                                              | `gifts/pages`            |
| `/gifts/settings`    | Настройки (the gear next to the tabs): «Нюансы» and categories                                                        | `gifts/settings-page`    |
| `/todos`             | Задачи: active tasks in due groups, «Кому» / category / search filters, quick add, done with undo                     | `todos/task-list`        |
| `/todos/archive`     | Архив: done and cancelled tasks, «Вернуть», «Показать ещё»                                                            | `todos/archive`          |
| `/todos/settings`    | Настройки (the gear next to the tabs): categories with emoji and active count                                         | `todos/settings`         |
| `/notes`             | Про нас: tabs «Про мене» / «Про учасник А» / «Усі», kind, category and search filters, quick add, cards               | `notes/note-list`        |
| `/notes/settings`    | Налаштування (the gear next to the tabs): note categories with emoji and note count                                   | `notes/settings`         |
| `/status`            | Состояние: API and database status                                                                                    | `status`                 |
| `/notifications`     | Телеграм: the bot, linked chats with «Тест» / «Отвязать», the schedule, the last deliveries                           | `notifications/page`     |

Unknown paths redirect to `/`. Routes are declared in `src/app/root/App.tsx`. A link to one gift is
`/gifts?gift=<id>` ([ADR 0013](../decisions/web/0013-deep-link-opens-a-record.md)): the tab that holds it opens its dialog.

## Home (`src/features/home`)

The home page shows one section's summary at a time, picked with a switcher
([ADR 0008](../decisions/web/0008-home-page-as-a-registry-of-section-summaries.md)).

```
home/
  page/              HomePage (title, switcher, the open summary, the «Состояние» link for phones), the summary
                     registry (summary-sections.ts), ?s= in the URL
  shopping-summary/
    data/            shopping-summary-api.ts (GET /api/shopping/summary, key ['shopping', 'summary']), its labels
    overview/        ShoppingSummary («Открыть список», states), SummaryContent (which cards show), «Список пуст 🎉»
    cards/           Нужно купить / Срочно / Куплено за 7 дней (SummaryKpis, FigureCard), «По отделам», «Купить в
                     первую очередь», «Покупаем чаще всего»
  expenses-summary/
    data/            summary-api.ts (GET /api/expenses/summary), the month and ?year=&month=, amounts and the goal
                     percent (money.ts), labels, figure-lines.ts (the empty month, the «Вне лимитов» line, the
                     «Прогноз» lines)
    overview/        ExpensesSummary (month picker, «Открыть расходы», loading and error), SummaryContent (which
                     cards show), the empty month, the month picker
    figures/         the four figure cards (KpiCards, one KpiCard), «Прогноз», «Кто сколько потратил» and «Топ-5
                     категорий» (SpendingCards, AmountsCard), and card-lines.ts (their captions and lines)
    limits/          «Лимиты»: the card, LimitTable (computer), LimitList (phone), the carry-over and plan notes
                     under a row, the fill bar, the rows with «ИТОГО»
  gifts-summary/
    data/            summary-api.ts (GET /api/gifts/summary, key ['gifts', 'summary']), recipient labels, sums and dates
    overview/        GiftsSummary (states, «Открыть подарки»), SummaryContent (figures, «🔥 Очень хочу» full width,
                     then occasions and «нюансы» side by side), «Желаний пока нет»
    cards/           a figure card per person (top border in their colour) and «Всего», «Ближайшие поводы», «Нюансы»
                     read-only with «Изменить» → /gifts/settings (both with person circles), the titled card they share
    persons/         person-colors.ts (its own copy of the Gifts person → theme colour mapping), PersonAvatar
    top-wishes/      «🔥 Очень хочу»: a tinted block per person (side by side from md), PersonWishes
  todos-summary/
    data/            todos-summary-api.ts (GET /api/todos/summary, the in-place done tick), labels and due dates
    view/            TodosSummary (states, «Сделано за неделю», «Открыть дела»), the three assignee cards, «На сегодня»
```

- `summary-sections.ts` lists every section with its summary component, or `null` while it has none: the switcher
  shows those disabled, marked «скоро». A new summary is its own folder here plus one line in the list. A missing or
  unknown `?s=` opens the first built summary.
- «Бюджет» is the old sheet's «Сводка»: Доходы (by person), Расходы (against the monthly limit, and «Вне лимитов: N
  трат на S» only when the month has expenses marked «Не в лимиты»), Итог месяца (after the jar), Копилка (against
  the goal); the limits, quarterly ones marked «(квартал)», with «ИТОГО» = the expenses that count against the limits
  plus the overspend carried in, against the monthly limit, and what may still be spent per day; under a row
  «перенос N» (carried in), «→ след. мес. N» (moves on) and «план N» (planned), each only when it is not zero;
  «Прогноз» (expected expenses, planned, the expected result, what stays of the monthly limit, «Открыть план»); who
  spent what; the top five categories. Its query key is `['expenses', 'summary', month]`, under the Expenses prefix
  (`moduleKeys.expenses` in `src/platform/client/query-client.ts`), so every write on the Бюджет pages refreshes it
  ([ADR 0009](../decisions/web/0009-writes-refresh-their-backend-module.md)). «Открыть расходы» opens the same month. A month
  with no entries and no plans shows the empty state.
- The summary keeps its own labels and formatters: features never import each other. Rules both features show keep
  one definition per side with the same test cases: the savings goal percent is rounded down on both «Копилка» cards
  (`goalPercentOf` here, `goalPercent` in `expenses/savings-goal/goal-progress.ts`), so 100 % means the goal is reached;
  the month helpers and the month picker are copies of the `expenses` ones.
- «Покупки» shows the list at a glance: three figure cards, the departments with needed items, up to eight next items
  (urgent first), the five most bought, and «Открыть список». An empty list says «Список пуст 🎉».
- «Дела» (`?s=todos`): a card per учасник А, учасник Б, Общее with the active count, «просрочено N» in red and «сегодня N»;
  «Сделано за неделю»; «На сегодня», up to eight overdue, today's and urgent tasks from the summary's `focus`, each
  ticked done in place (struck through while saving), with «Все на сегодня» (`/todos?when=today`); the card is left out
  when there are none. Its query key is `['todos', 'summary']`, so every Todos write refreshes it.

## Expenses (`src/features/expenses`)

The «Бюджет» section (named «Расходы» before; the URLs stay `/expenses`): pages of the old expenses Google Sheet, as
tabs of one section ([ADR 0006](../decisions/web/0006-section-pages-as-tabs-with-state-in-the-url.md)).

```
expenses/
  data/             expenses-api.ts and savings-api.ts (React Query reads), writes-api.ts (save / delete hooks of
                    expenses, incomes and savings movements; the queued add of an expense and the expenses waiting for
                    the network), formatting (signed amounts too), Ukrainian enum labels,
                    months
  write-data/       what every write shares: write-hooks-api.ts (the Writer shape, useSave / useChange / useRemove,
                    If-Match, the Idempotency-Key hook, the module refresh) and write-errors-api.ts (Ukrainian text of
                    a failed write)
  section/          ExpensesSection (title, month picker, tabs and the «Налаштування» gear, <Outlet />), the list of pages
  url-state/        the month (?year=&month=), the Расходы period (?from=&to=, its checks) and filters
                    (?category=&payer=, ?person=) in the URL
  month-view/       parts every month page uses: the toolbar row with the add button, the paged list card
                    (loading/empty/error, the rows, «Показать ещё»), the filter select
  entry-editing/    form logic shared by every entry: field checks, default date, the open-dialog state, useEntryForm
  entry-dialogs/    the add / edit dialog frame, the delete confirmation, the row «⋮» menu (with an optional step of
                    its own), amount, person and category fields
  expense-list/     «Расходы» page: which expenses it shows (use-shown-expenses.ts: month or period, filters, from the
                    URL), phone list, computer table, the «вне лимитов» chip, «Очікують мережі» (expenses added offline)
  expense-filters/  the row above the expenses: category and «Кто» filters, «Период», «Добавить расход»
  expense-editing/  the expense form (values ↔ request, «Не в лимиты») and its dialogs
  income-list/      «Доходы» page: filter, «Добавить доход», phone list, computer table
  income-editing/   the income form and its dialogs
  savings-page/     «Копилка» page: balance card, «По месяцам» and its rows, signed amounts
  savings-movements/ «Движения за месяц»: the open month's movements (phone list, computer table) with add / edit /
                    delete
  savings-editing/  the savings form (direction + positive amount → signed request) and its dialogs
  savings-goal/     «План копилки» card on Копилка: percent ring, now / goal / left, or a link to set a goal
  budget-data/      budget-api.ts (the budget read) and budget-writes-api.ts (settings and spending limit writes)
  settings-page/    «Налаштування» page: the monthly limit and savings goal form, the spending limits list,
                    amount-steps.ts (the step in force and the one before: «з грудня 2026 · раніше 7 000,00 ₴»;
                    a change saved ahead: «з квітня 2027 — 6 000,00 ₴»)
  limit-editing/    the spending limit form (name, month / quarter, amount, categories, «Діє з» when changing), its
                    dialogs and MonthField (the «Діє з» month input, also used by the settings card)
  planned-data/     planned-api.ts (the month's plans, «Запланировано») and planned-writes-api.ts (plan writes and
                    «Записать как расход»)
  forecast-page/    «Прогноз» page: «Запланировано» (PlannedTotal), «Добавить план», phone list, computer table
  planned-editing/  the plan form (name, category, who, amount), the record form (date, payment, comment) and their
                    dialogs
```

- The month defaults to the current one; the arrows change `?year=&month=`, so a link opens the same month.
- «Расходы» can show any days instead of the month: «Период» adds `?from=&to=` (the open month's first and last day to
  start), hides the month picker and sends `from`/`to` instead of `year`/`month`; the filters work with it and «К
  месяцу» drops it. Both dates set, «с» not after «по» and at most 366 days are checked before anything loads.
  Switching tabs keeps only the month, so Доходы and Копилка stay month-based.
- Lists load 50 rows a page with `useInfiniteQuery` and «Показать ещё». The Расходы and Доходы pages show no month
  total; an overall summary will be a page of its own.
- Expenses, incomes and savings movements are added, changed and deleted in dialogs
  ([ADR 0007](../decisions/web/0007-editing-in-dialogs-with-idempotency-and-versions.md)): a create sends an
  `Idempotency-Key` (one per opened form, kept while the same data is retried), an edit sends the row's `version` in
  `If-Match`, and a delete asks first. A success invalidates every query of the Expenses module
  (`moduleKeys.expenses`, `['expenses']`): the lists, the budget, the plans and the home summary
  ([ADR 0009](../decisions/web/0009-writes-refresh-their-backend-module.md)); a 404 or `expenses.changed_meanwhile` reloads them
  too. Only the queries on screen refetch; the rest refetch when they are shown again.
- Adding an expense also works offline ([SDD 007](../specs/web/expenses/007-offline-expense-add/README.md), web ADR 0022):
  the add is a queued write (`useSaveExpense(false)` → `useQueuedWrite(addExpenseRequest)`) with the form's
  `Idempotency-Key`. Offline the dialog closes at once, a snackbar says «Витрата додасться, коли з’явиться мережа», and
  the expense is listed under «Очікують мережі» above the list (`usePendingExpenses`: the paused queued writes to
  `POST /api/expenses`, also after a restart) until it is sent; then the module's queries refresh. A server error is
  sent again by itself (three times) with the same key. Edits and deletes, incomes and the jar stay online-only.
- «Налаштування» (`/expenses/settings`, no month picker, not a tab) reads `/api/expenses/budget`. The monthly limit and
  the savings goal are one form saved with the budget's `version` in `If-Match` (empty = 0 = none); spending limits
  are added (`Idempotency-Key`), changed (`If-Match`) and deleted in dialogs like entries. Like every write, a budget
  write invalidates the module's queries, so the home summary's limits and goal follow. The settings are changed
  through `useChange` (a write with no create or delete), bound to the budget's version.
- A limit amount applies from a month ([ADR 0018](../decisions/web/0018-limit-change-applies-from-a-month.md),
  [SDD 006](../specs/web/expenses/006-limit-amounts-by-month/README.md)): changing a spending limit, and the settings form,
  show a native month field «Діє з» («Ліміт діє з» on the settings card) that starts at the current month in
  Europe/Kyiv (`kyivMonthText` in `data/month.ts`) and is sent as that month's first day (`amountFrom`,
  `monthlyLimitFrom`; the server moves a quarterly limit's to the quarter start) only when the amount differs from the
  one in force or the month was moved: an explicit month replaces every later step, so a rename or a goal-only save
  leaves it out. A new limit has no such field. The page reads `amounts` / `monthlyLimits` only to caption the step in
  force today, the amount before it and the next change saved ahead; every limit and carry figure stays on the server.
- An expense marked «Не в лимиты» counts in the month's totals but in no limit and no carry-over; the lists mark it
  with a small «вне лимитов» chip.
- «Прогноз» (`/expenses/forecast`) lists the open month's planned expenses (`/api/expenses/planned?year=&month=`) with
  their total «Запланировано». Plans are added (`Idempotency-Key`), changed (`If-Match`) and deleted in dialogs like
  entries and refresh the module's queries. «Записать как расход» in a plan's «⋮» menu asks for the date
  (today), the payment and a comment and posts `/api/expenses/planned/{id}/record` with the plan's version in
  `If-Match`: the plan becomes an expense and is gone; like every write it refreshes the module's queries.
- «Копилка» also shows «План копилки»: the balance today against the budget's savings goal.
- «Копилка» shows the jar's balance today (`/api/expenses/savings/months`), the open month's movements with its
  start / in / out / end figures (`/api/expenses/savings`), and every month; a month in that list opens it.
- Below `md` a list is a compact MUI `List`; from `md` it is a `Table` (`useMediaQuery`).
- A new page (Обзор, Лимиты, Платежи, По месяцам, Категории) is an entry in
  `section/expenses-pages.ts`, a nested route in `App.tsx` and its own folder.

## Shopping (`src/features/shopping`)

The shared shopping list of the old «🛒 Список покупок» sheet and its bot, as tabs Список and История plus the
«Настройки» gear ([ADR 0006](../decisions/web/0006-section-pages-as-tabs-with-state-in-the-url.md)); live for a family
([ADR 0012](../decisions/web/0012-live-shared-list-with-optimistic-ticks-and-polling.md)). Specifications:
[docs/specs/shopping/001-shopping-list](../specs/web/shopping/001-shopping-list/README.md),
[002-name-suggestions](../specs/web/shopping/002-name-suggestions/README.md),
[003-history-by-month](../specs/web/shopping/003-history-by-month/README.md).

```
shopping/
  data/                 shopping-api.ts (the list with 20 s polling, ⭐ Частые, department match, name suggestions),
                        item-writes-api.ts (add with Idempotency-Key, edit / delete with If-Match, clear cart, undo,
                        the shared write hook),
                        status-api.ts (the optimistic tick), item-status.ts, write-failure-api.ts (Ukrainian text), labels;
                        the tick, add and clear cart are queued writes (web ADR 0022)
  section/              ShoppingSection (title with counts, «Я», tabs, gear, <Outlet />), the page list, use-me.ts
  quick-add/
    entry/              the sticky card: field, «Срочно», department preview, ⭐ chips, the undo snackbar, use-quick-add
    name-suggestions/   the field as a free-text Autocomplete suggesting names for the segment being typed, its
                        option, name-segment.ts (pure), the debounced query hooks
  list-page/            «Список»: department cards in store order, item rows, «В корзине», the grouping
  item-editing/         the item dialog (name, quantity, note, department, Срочно, Удалить) and its form
  page-parts/           form and confirm dialogs, the «⋮» menu, loading / error / offline / empty states
  history-page/         «История»: months («Ноябрь 2026 · 38 покупок») with day cards, «Вернуть в список», delete,
                        «Показать ещё», history-groups.ts (pure day and month grouping)
  settings-page/        «Настройки»: the page and the «Список» card (cart hours, frequent days)
  department-settings/  «Отделы»: order with up / down, add / rename / delete
  keyword-settings/     «Слова для отделов»: search, department filter, add / edit / delete, «выучено»
```

- Query keys start with the Shopping prefix (`moduleKeys.shopping`, `['shopping']`); every write invalidates that
  prefix (list, frequent, history, departments, the home summary), as [ADR 0009](../decisions/web/0009-writes-refresh-their-backend-module.md) asks.
- Needed items are grouped by department in its sort order, urgent first, then oldest added; the cart is newest
  bought first. Moving an item to another department in the dialog teaches the dictionary on the server.
- «Я» (учасник Б / учасник А) starts on the signed-in person, a tap switches it for the tab (web ADR 0016); it is the author of adds and ticks.
- The quick add suggests names from everything ever added (`GET /api/shopping/items/suggestions`, key
  `['shopping', 'suggestions', query]`) for the text after the last `,` `;` or new line, 200 ms after typing pauses;
  a choice replaces only that segment and adds nothing, Enter without a highlighted option adds the text.
- Offline (web ADR 0022) the tick, the add (quick add, ⭐, «Повернути до списку») and «Прибрати куплене» wait in the
  queue and are sent in order when the network is back; the list keeps the optimistic change meanwhile and polling
  pauses (the tick's key `['queued-write', 'shopping', 'status']`). A queued add clears the field at once and says
  «Додасться, коли з’явиться мережа»; «Прибрати куплене» empties the cart at once and brings it back if refused.
- History months are local to the browser like the day groups; a month's count is of the loaded rows, «N+ покупок»
  while the next page may hold more of it (no API change).

## Gifts (`src/features/gifts`)

The old «🎁 Список подарков» sheet as a section with tabs ([ADR 0006](../decisions/web/0006-section-pages-as-tabs-with-state-in-the-url.md)):
«Список», «Подаренные», and «Настройки» behind the gear. Specification:
[specs/gifts/001-gifts-section](../specs/web/gifts/001-gifts-section/README.md).

```mermaid
flowchart LR
    pages["pages/ GiftsPage, ArchivePage"] --> list["list-view/ useGiftList, filters, GiftRows, states"]
    list --> url["url-state/ ?recipient=&category=&priority="]
    list --> data["data/ gifts-api (reads), *-writes-api, write-errors-api"]
    list --> rows["gift-table/ (md+) or gift-list/ (phone)"] --> parts["gift-rows/ name, actions, variants, group title"]
    pages --> giftEdit["gift-editing/ + variant-editing/"]
    settings["settings-page/"] --> detail["detail-editing/"] & category["category-editing/"]
    giftEdit & detail & category --> editing["editing/ dialogs, useEditForm"] --> data
    data --> platform["src/platform/client/api.ts"]
```

```
gifts/
  data/              gifts-api.ts (types from the contract, reads, query keys), writes-api.ts (Writer, useSave/useRemove,
                     useIdempotencyKey), gift-writes-api.ts (gift and status), settings-writes-api.ts (categories,
                     «нюансы»), write-errors-api.ts (Ukrainian text of a failed write, isStale)
  display/           Ukrainian labels of recipients, priorities and statuses; price, date, variant and plural formatting;
                     purchase.ts (the «🛒 купить до 12.12 · дарит Виталий» line, Kyiv today);
                     recipient-tones.ts (the person → theme colour mapping) and RecipientAvatar
  url-state/         ?recipient=&category=&priority= (unknown values ignored), filtering and grouping (with the price sum) in memory;
                     ?gift=<id> deep link (gift-link.ts, use-gift-link.ts, ADR 0013)
  section/           GiftsSection (title, tabs, gear, <Outlet />), the list of pages
  editing/           EditDialog, DeleteDialog, RowActions («⋮» with extra items), useEditForm, useEditorState, field checks
  gift-rows/         what a table row and a list row share: GiftName (link, notes), GiftActions (status, «⋮»),
                     VariantLinks, GroupTitle (a person's circle, name, count and sum)
  gift-table/        GiftTable (columns, a coloured header row per person), GiftTableRow (variants in a sub-row)
  gift-list/         GiftList, PersonBlock (a coloured block per person), ListRows, GiftListRow (compact row, chips,
                     variants in a Collapse)
  list-view/         useGiftList (the controller of a tab), GiftFilters, GiftRows (table from md, list below), ListStatus,
                     StatusSnackbar
  pages/             GiftsPage («Список»), ArchivePage («Подаренные»)
  gift-editing/      GiftEditor, GiftDialog (GiftFields, OccasionFields, PurchaseFields «Кто дарит» / «Купить до»),
                     gift-form.ts (values ↔ GiftRequest, checks)
  variant-editing/   VariantsEditor (up to 20 rows), VariantRow, PriceField
  settings-page/     GiftSettingsPage, SettingsCard, DetailsCard («Нюансы» by person), CategoriesCard
  detail-editing/    the «нюанс» form and its dialogs
  category-editing/  the category form and its dialogs
```

- The API filters only by `archived`; the person and category filters run in memory over the tab's one list (a few
  hundred gifts at most), so a filter change sends no request. Without a person filter both tabs group by person
  (a coloured header with the count and the sum); with one, the rows are flat and the filter says who.
- Each person has one theme colour (`display/recipient-tones.ts`, docs/design.md «Person colours»); the home summary
  keeps its own copy of the mapping, because features never import each other.
- Writes follow [ADR 0007](../decisions/web/0007-editing-in-dialogs-with-idempotency-and-versions.md): creates send an
  `Idempotency-Key`, gift, status and «нюанс» edits send the `version` in `If-Match` (categories have none), a 409
  `gifts.changed_meanwhile`, a 412 or a 404 reload the list. Every Gifts write (gift, status, category, «нюанс»)
  invalidates the whole Gifts prefix (`moduleKeys.gifts`, `['gifts']`): both tabs, the settings and the home summary
  ([ADR 0009](../decisions/web/0009-writes-refresh-their-backend-module.md)).
- «Подарено» sends `{ status: 'Gifted', giftedOn: null }` (the server takes today in Kyiv); «Не актуально» and
  «Вернуть в список» send `Dropped` and `Wanted`. The edit dialog never changes the status.
- The editing frame is a copy of the Expenses one adapted to the `gifts.*` codes, because features never import each
  other.
- «Кто дарит» and «Купить до» ([SDD gifts 002](../specs/web/gifts/002-gift-purchase-todo/README.md)): with both set the
  server makes the giver's to-do and the Telegram reminder; a gift write therefore also invalidates the Todos prefix.
  A wanted gift shows the purchase line under its name (red after the day).

### Tests

`cd web && npx vitest run src/features/gifts src/features/home/gifts-summary`: unit tests of `display/formatting`,
`url-state/gift-filters`, `editing/field-checks`, `data/write-errors-api`, `gift-editing/gift-form`,
`detail-editing/detail-form`, `category-editing/category-form`; component tests of `gift-table/GiftTable`,
`gift-list/GiftList`,
`editing/EditDialog` (and `DeleteDialog`), `section/GiftsSection`; page tests of `pages/GiftsPage`,
`pages/ArchivePage`, `settings-page/GiftSettingsPage` and `home/gifts-summary/overview/GiftsSummary` with a stubbed
`fetch`.

## Todos (`src/features/todos`)

The family's to-do list «Дела» ([ADR 0011](../decisions/web/0011-todos-grouped-list-quick-add-optimistic-done.md),
[SDD](../specs/web/todos/001-todos-section/README.md)).

```
todos/
  data/          todos-api.ts (task list infinite query, one task), categories-api.ts, labels.ts (Ukrainian enums,
                 priority marks), due-date.ts (Kyiv today, due groups, «сегодня / завтра / пн 30.11»)
  writes/        task-writes-api.ts (create / edit / delete, Idempotency-Key; the queued quick add), status-api.ts
                 (optimistic move between lists as a queued write, undo), steps-api.ts, category-writes-api.ts, failures-api.ts (Ukrainian text of a failed write)
  section/       TodosSection (title, tabs «Задачи» / «Архив», the gear), the list of pages
  url-state/     the filters (?who=&category=&q=) and their mapping to the API query, the debounced search
  task-filters/  «Кому» chips, the category select, the search field
  task-list/     «Задачи» page: quick add, the due groups, the done tick with «Отменить»
  task-row/      a task row: round tick, title, the wrapping meta line (priority, date, category, steps, notes,
                 assignee, status)
  task-dialog/   the task dialog (full screen on a phone), its fields, the due date with quick chips, task-form.ts
  task-steps/    «Шаги»: the checklist editor, saved at once for an existing task, kept in the form for a new one
  feedback/      loading / empty / error states, «Показать ещё», the result snackbar, the delete confirmation
  archive/       «Архив» page and its row with «Вернуть»
  settings/      «Настройки»: categories list, add / change dialog, delete with the count of tasks that lose it
```

- Query keys: `['todos', 'tasks', view, query]`, `['todos', 'task', id]`, `['todos', 'categories']`; the home
  summary's `['todos', 'summary']`. Every write invalidates `['todos']`.
- Day headings (FR-001, `data/day-groups.ts`): «Просрочено», «Сегодня», «Завтра», one per later due day («Пн, 30
  ноября»), «Без срока»; the archive by the Kyiv day of completion («Сегодня», «Вчера», …). Today is the Kyiv date. Lists load 50 tasks a page with «Показать ещё».
- Filters: «учасник А» and «учасник Б» send `assignee` twice (the person and `Shared`), «Общее» only `Shared`; the category is
  an id or `none` (`withoutCategory=true`); the search reaches the URL 300 ms after typing stops. The date filter
  (`url-state/date-filter.ts`, `?when=&from=&to=`) is «Срок» on the active list (`dueFrom` / `dueTo` /
  `withoutDueDate`) and «Когда сделано» in the archive (`completedFrom` / `completedTo`). Switching tabs keeps «Кому»,
  category and search, not the date choice; the gear drops them all.
- Quick add creates a task for the chosen «Кому» («Общее» for «Все»), Обычно, no date, with an `Idempotency-Key`
  renewed after each success; the field clears and keeps focus. The pencil opens the full form with the typed title.
- The done tick and «Вернуть» are optimistic: the row leaves its list at once and comes back with the reason if the
  write fails. «Отменить» waits for the tick to be saved, reads the task again (the tick changed its version) and
  restores its previous status.
- Offline (web ADR 0022) the done tick, «Вернуть» and the quick add are queued writes: the row stays gone, the quick
  add clears its field and says «Додасться, коли з’явиться мережа». A move refused as stale (`409`) reads the task
  (`GET /api/todos/tasks/{id}`) and is sent once more with its new version: the last write wins.
- The task dialog edits title, «Кому», «Поставил(а)», status, priority, due date («Сегодня», «Завтра», «На выходных»,
  «Без срока»), category, notes and steps. Edits send the version of the task as the dialog's query holds it now, so
  steps saved meanwhile do not cause a conflict; a 409 reloads the task into the form, a 404 says it is gone.

## Notes (`src/features/notes`)

«Про нас»: what the family members like, dislike and should know about each other
([ADR 0017](../decisions/web/0017-notes-section-person-tabs-me-first.md), [SDD](../specs/web/notes/001-notes-section/README.md)). It
is in the side menu under the main five (`moreSections` in `app/shell/navigation/sections.ts`) and, on a phone, in the
bottom bar's «Ще» sheet ([ADR 0019](../decisions/web/0019-phone-more-sheet-in-the-bottom-bar.md)) and on the home page.

```
notes/
  data/          notes-api.ts (the list query), categories-api.ts, labels.ts (kinds, people, the quick-add prompt,
                 the card footer), note-groups.ts (cards by category), use-me.ts (the signed-in person from
                 platform/client/member-api)
  writes/        note-writes-api.ts (create with Idempotency-Key, edit / delete with If-Match), category-writes-api.ts,
                 failures-api.ts (Ukrainian text of a failed write)
  section/       NotesSection (title, the person tabs, the gear), NoteTabs, notes-tabs.ts (tab ↔ person, labels)
  url-state/     filters.ts (?kind=&category=&q= ↔ the API query), use-note-filters.ts (the tab and the filters, the
                 debounced search)
  note-filters/  NoteFilters, KindChips, CategorySelect, SearchField
  note-list/     NotesPage, NoteGroups, QuickAdd and use-quick-add.ts
  note-card/     NoteCard, KindMark, PersonAvatar, the card grid
  note-dialog/   NoteDialog (full screen on a phone, 560 px on a computer), NoteFields, SegmentedField, note-form.ts,
                 use-note-form.ts
  feedback/      ListStatus (skeleton cards, empty, error), ResultSnackbar, ConfirmDeleteDialog
  settings/      «Налаштування»: categories with their note count, add / change dialog, delete with the count of notes
                 that lose it
```

- Tabs (`?about=`): `me`, `partner`, `all` for a member with a person (default `me`); `vitaliy`, `maria`, `all` for a
  member without one (default `all`); a name in a link opens the matching tab for either member. The tabs and the list
  wait for `/api/identity/me`, so the default tab never jumps.
- Query keys: `['notes', 'items', query]`, `['notes', 'categories']`; every write invalidates `['notes']`.
- Filters stay across the tabs; «Скинути фільтри» drops them and keeps the tab. The search reaches the URL 300 ms
  after typing stops.
- Quick add creates a note about the tab's person (the person toggle in «Усі»), with the chosen kind and no category;
  one `Idempotency-Key` per text, renewed after success. The pencil opens the dialog with the typed text.
- The dialog's save and delete send the version its values were loaded from, so a list refetched meanwhile never lets
  a save overwrite the partner's change; a 409 (save or delete) reloads the list and the form takes the note and its
  new version together; a 404 closes the dialog and says the note was deleted.

## Notifications (`src/features/notifications`)

The «Телеграм» service page of the one Telegram bot ([SDD](../specs/web/notifications/001-telegram-page/README.md)): linked
in the side menu under «Состояние» and from the home page on a phone.

```
notifications/
  data/   notifications-api.ts (GET /api/notifications/status under ['notifications']), notification-writes-api.ts
          (unlink invalidates the prefix; the test is sent at once, no key), labels.ts (audiences, delivery titles,
          Kyiv time)
  page/   NotificationsPage, InfoCard, BotCard (not configured / @username and «Открыть бота» / Telegram unreachable,
          the link steps), ScheduleCard, DeliveriesCard
  chats/  ChatsCard (Виталий, Маша, Семейная группа; «Тест», «Отвязать» with UnlinkDialog and a snackbar), ChatRow
```

Chats are linked in Telegram (`/start`, «Я учасник Б / Я учасник А», the bot added to the group); the page never asks for a
chat id. Todos marks a task made from a gift with 🎁 and links it back with `task-row/GiftSourceLink`
(`/gifts?gift=<id>`).

## Sign-in (`src/features/identity`)

Only the family members use the site ([ADR 0015](../decisions/web/0015-sign-in-gate-with-google-button-and-bearer-token.md),
[SDD](../specs/web/identity/001-sign-in/README.md)).

```
identity/
  data/     identity-api.ts (useSignIn, useSignOut, useCurrentMember under ['identity', 'me']), google-identity.ts
            (loads accounts.google.com/gsi/client once, the button and One Tap with auto_select, off after «Вийти»), sign-in-errors.ts
            (problem code → Ukrainian text), use-session.ts (the token store as React state)
  sign-in/  SessionGate (the app or the sign-in screen), SignInPage, GoogleButton and use-google-button.ts (loading,
            retry)
  member/   MemberMenu (avatar button, name, e-mail, «Профіль», «Вийти»), MemberAvatar (Google picture or the first letter)
  profile/  ProfilePage (`/profile`: member, «У домі», Telegram), SignOutButtons («Вийти», «Вийти на всіх пристроях» with a
            confirmation, api ADR 0046), TelegramRow, profile-api.ts (the person's chat
            from getNotificationsStatus)
```

- `SessionGate` wraps every route in `App.tsx`. Without a token the same URL shows the sign-in screen, so the page
  that was opened shows after sign-in; there is no `/sign-in` route.
- The token is the API's session token, kept in `localStorage` (`home.session`) by `src/platform/session/session.ts` and read
  synchronously at start. `src/platform/session/session-middleware.ts` adds `Authorization: Bearer` to every call of the
  client; a `401` to the stored token clears it as expired and the screen says «Сесія закінчилась, увійдіть знову».
  Other tabs follow through the `storage` event.
- Any change of the session (sign-in, «Вийти», expiry, another tab) clears the whole React Query cache, so no data of
  one session shows in the next. «Вийти» calls `POST /api/identity/sign-out` best effort and signs the device out
  even when it fails.
- Pages start on the signed-in person (web ADR 0016): `useSignedInPerson()` from `src/platform/client/member-api.ts` is
  the default of Покупки «Я» (a tap overrides it for the tab), Справи `?who=` and Подарунки `?recipient=` (the URL
  wins; «Усі» writes `all`).
- The Google client id is the public build variable `VITE_GOOGLE_CLIENT_ID`; without it the screen says «Вхід ще не
  налаштовано». The sign-in texts are Ukrainian.

## API client (`src/api-client`)

- `generated/api.ts`: types generated from the backend contract. Never edited by hand.
- `createApiClient({ baseUrl, fetch })`: an `openapi-fetch` client that sends cookies.
- `apiCall(request)`: unwraps a response or throws `ApiError` with the HTTP status, the problem `code` and field
  errors keyed by camelCase field name, ready for a form.
- `newIdempotencyKey()`: a key for requests that must not run twice.
- `Schema<'SystemStatus'>`: a named schema type, so components can type their props from the contract.

## App

- Server state lives in React Query. Every read of a backend module starts its query key with the module's prefix
  (`src/platform/client/query-client.ts`), and every write invalidates that whole prefix, so a page or summary of another
  feature that shows the same module's data refreshes too ([ADR 0009](../decisions/web/0009-writes-refresh-their-backend-module.md)).
  Failures with a 4xx status are not retried.
- Offline (web ADR 0022): the cache of every read that has data is kept in IndexedDB (`home-cache`) for 7 days and restored at
  start, versioned by the hash of the API contract and removed on every session change. Writes fail at once offline
  (`networkMode: 'always'`), except the queued writes (`src/platform/offline`): a serialisable request under the key
  `['queued-write', …]` that pauses offline, is kept across a restart and is sent when the network is back; `404`
  counts as done, `409`/`412` rereads the version and resends once (last write wins). A request without an answer is a
  `NetworkError` with a Ukrainian message and counts the app offline for 15 s (`src/platform/client/connectivity.ts`),
  so reads keep their data and wait instead of showing an error. Every main page's default data (lists, home
  summaries, the current month, settings) is loaded at start and again when the network is back, when the app is
  shown and every 5 min (`app/pwa/OfflineSync`), so pages work offline without being opened first; a page without kept
  data shows `OfflineNotice` instead of loading forever. An answer whose message is not Ukrainian (a framework default)
  gets a Ukrainian text by status in `ApiError`. The top bar shows «Офлайн»,
  «Очікує: N» and «Не вдалося зберегти: …».
- The service worker (web ADR 0021, `vite-plugin-pwa`, `injectManifest`) precaches the built shell and answers
  navigations with `index.html`; it never caches the API. A new deploy waits for «Оновити» in the snackbar «Доступна
  нова версія». It shows the API's push messages and opens their page on a tap.
- `index.html` has `noindex` and `robots.txt` disallows everything.
- `public/staticwebapp.config.json` sends unknown paths to `index.html` on Azure Static Web Apps and serves
  `/service-worker.js`, `/index.html` and `/site.webmanifest` with `no-cache`; other static hosts ignore it.
- UI text is Ukrainian (ADR 0014, one locale in `src/platform/client/locale.ts`); screens are designed for a phone first. Look, theme and layout: [design rules](../rules/design.md).
