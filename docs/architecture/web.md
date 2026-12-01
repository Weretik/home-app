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
                  offline sync of every main page's data (OfflineSync, offline-data.ts) (ADR-0048)
    service-worker/ the service worker (own tsconfig) and its pure push rules (push-notification.ts) (ADR-0047)
    theme/        palette, theme, phone and touch overrides (design rules), light/dark/system switch
                  (docs/design.md)
    shell/        frame/ the layout and header; navigation/ side menu, bottom bar with the «Ще» sheet, the list of
                  sections
  api-client/     generated/ types (never edited), client/ createApiClient, apiCall, ApiError, NetworkError, newIdempotencyKey
  platform/
    client/       the API client instance (VITE_API_URL) with the session middleware, the signed-in member and person
                  (member-api.ts, web design decisions), the query client with each backend module's query key prefix
                  (query-client.ts), the offline mark after a request without an answer (connectivity.ts), the interface locale
                  `uk-UA` (locale.ts)
    session/      the session token store (session.ts) and the middleware that adds the bearer token and ends the
                  session on a 401 (session-middleware.ts)
    offline/      cache/ the IndexedDB cache (query-persistence.ts) and when it is synced (offline-sync.ts); queue/
                  queued writes (queued-request.ts, queued-write-api.ts, use-queued-write.ts); status/ the network
                  state (network-status.ts, use-network-status.ts) and the «no data kept yet» notice (OfflineNotice)
                  (ADR-0048)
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
`/gifts?gift=<id>` ([Web design decisions](web.md#a-deep-link-opens-one-record-through-a-query-parameter-on-its-list-giftid)): the tab that holds it opens its dialog.

## Home (`src/features/home`)

The home page shows one section's summary at a time, picked with a switcher
([Web design decisions](web.md#the-home-page-shows-one-section-summary-at-a-time-picked-from-a-registry)).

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
  ([ADR-0033](../adr/0033-writes-refresh-their-backend-module.md)). «Открыть расходы» opens the same month. A month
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
tabs of one section ([ADR-0031](../adr/0031-section-pages-as-tabs-with-state-in-the-url.md)).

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
  ([ADR-0032](../adr/0032-editing-in-dialogs-with-idempotency-and-versions.md)): a create sends an
  `Idempotency-Key` (one per opened form, kept while the same data is retried), an edit sends the row's `version` in
  `If-Match`, and a delete asks first. A success invalidates every query of the Expenses module
  (`moduleKeys.expenses`, `['expenses']`): the lists, the budget, the plans and the home summary
  ([ADR-0033](../adr/0033-writes-refresh-their-backend-module.md)); a 404 or `expenses.changed_meanwhile` reloads them
  too. Only the queries on screen refetch; the rest refetch when they are shown again.
- Adding an expense also works offline ([SDD 007](../specs/web/expenses/007-offline-expense-add/README.md), ADR-0048):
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
- A limit amount applies from a month ([Web design decisions](web.md#a-limit-change-says-from-which-month-it-applies),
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
«Настройки» gear ([ADR-0031](../adr/0031-section-pages-as-tabs-with-state-in-the-url.md)); live for a family
([ADR-0034](../adr/0034-live-shared-list-with-optimistic-ticks-and-polling.md)). Specifications:
[docs/specs/shopping/001-shopping-list](../specs/web/shopping/001-shopping-list/README.md),
[002-name-suggestions](../specs/web/shopping/002-name-suggestions/README.md),
[003-history-by-month](../specs/web/shopping/003-history-by-month/README.md).

```
shopping/
  data/                 shopping-api.ts (the list with 20 s polling, ⭐ Частые, department match, name suggestions),
                        item-writes-api.ts (add with Idempotency-Key, edit / delete with If-Match, clear cart, undo,
                        the shared write hook),
                        status-api.ts (the optimistic tick), item-status.ts, write-failure-api.ts (Ukrainian text), labels;
                        the tick, add and clear cart are queued writes (ADR-0048)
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
  prefix (list, frequent, history, departments, the home summary), as [ADR-0033](../adr/0033-writes-refresh-their-backend-module.md) asks.
- Needed items are grouped by department in its sort order, urgent first, then oldest added; the cart is newest
  bought first. Moving an item to another department in the dialog teaches the dictionary on the server.
- «Я» (учасник Б / учасник А) starts on the signed-in person, a tap switches it for the tab (web design decisions); it is the author of adds and ticks.
- The quick add suggests names from everything ever added (`GET /api/shopping/items/suggestions`, key
  `['shopping', 'suggestions', query]`) for the text after the last `,` `;` or new line, 200 ms after typing pauses;
  a choice replaces only that segment and adds nothing, Enter without a highlighted option adds the text.
- Offline (ADR-0048) the tick, the add (quick add, ⭐, «Повернути до списку») and «Прибрати куплене» wait in the
  queue and are sent in order when the network is back; the list keeps the optimistic change meanwhile and polling
  pauses (the tick's key `['queued-write', 'shopping', 'status']`). A queued add clears the field at once and says
  «Додасться, коли з’явиться мережа»; «Прибрати куплене» empties the cart at once and brings it back if refused.
- History months are local to the browser like the day groups; a month's count is of the loaded rows, «N+ покупок»
  while the next page may hold more of it (no API change).

## Gifts (`src/features/gifts`)

The old «🎁 Список подарков» sheet as a section with tabs ([ADR-0031](../adr/0031-section-pages-as-tabs-with-state-in-the-url.md)):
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
                     ?gift=<id> deep link (gift-link.ts, use-gift-link.ts, web design decisions)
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
- Writes follow [ADR-0032](../adr/0032-editing-in-dialogs-with-idempotency-and-versions.md): creates send an
  `Idempotency-Key`, gift, status and «нюанс» edits send the `version` in `If-Match` (categories have none), a 409
  `gifts.changed_meanwhile`, a 412 or a 404 reload the list. Every Gifts write (gift, status, category, «нюанс»)
  invalidates the whole Gifts prefix (`moduleKeys.gifts`, `['gifts']`): both tabs, the settings and the home summary
  ([ADR-0033](../adr/0033-writes-refresh-their-backend-module.md)).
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

The family's to-do list «Дела» ([Web design decisions](web.md#to-dos-are-a-list-grouped-by-day-with-quick-add-an-optimistic-done-tick-and-steps-saved-at-once),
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
- Offline (ADR-0048) the done tick, «Вернуть» and the quick add are queued writes: the row stays gone, the quick
  add clears its field and says «Додасться, коли з’явиться мережа». A move refused as stale (`409`) reads the task
  (`GET /api/todos/tasks/{id}`) and is sent once more with its new version: the last write wins.
- The task dialog edits title, «Кому», «Поставил(а)», status, priority, due date («Сегодня», «Завтра», «На выходных»,
  «Без срока»), category, notes and steps. Edits send the version of the task as the dialog's query holds it now, so
  steps saved meanwhile do not cause a conflict; a 409 reloads the task into the form, a 404 says it is gone.

## Notes (`src/features/notes`)

«Про нас»: what the family members like, dislike and should know about each other
([Web design decisions](web.md#про-нас-is-a-section-of-its-own-with-person-tabs-про-мене-first), [SDD](../specs/web/notes/001-notes-section/README.md)). It
is in the side menu under the main five (`moreSections` in `app/shell/navigation/sections.ts`) and, on a phone, in the
bottom bar's «Ще» sheet ([Design rules](../rules/design.md#the-phones-bottom-bar-ends-with-ще-a-sheet-with-every-other-page)) and on the home page.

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
  page/   NotificationsPage, InfoCard, BotCard (not configured / @username and «Відкрити бота» / Telegram unreachable,
          the link steps), ScheduleCard, DeliveriesCard
  chats/  ChatsCard (member A, member B, the family group; «Тест», «Відв’язати» with UnlinkDialog and a snackbar), ChatRow
```

Chats are linked in Telegram (`/start`, «Я учасник Б / Я учасник А», the bot added to the group); the page never asks for a
chat id. Todos marks a task made from a gift with 🎁 and links it back with `task-row/GiftSourceLink`
(`/gifts?gift=<id>`).

## Sign-in (`src/features/identity`)

Only the family members use the site ([ADR-0046](../adr/0046-sign-in-gate-with-google-button-and-bearer-token.md),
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
            confirmation, ADR-0049), TelegramRow, profile-api.ts (the person's chat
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
- Pages start on the signed-in person (web design decisions): `useSignedInPerson()` from `src/platform/client/member-api.ts` is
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
  feature that shows the same module's data refreshes too ([ADR-0033](../adr/0033-writes-refresh-their-backend-module.md)).
  Failures with a 4xx status are not retried.
- Offline (ADR-0048): the cache of every read that has data is kept in IndexedDB (`home-cache`) for 7 days and restored at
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
- The service worker (ADR-0047, `vite-plugin-pwa`, `injectManifest`) precaches the built shell and answers
  navigations with `index.html`; it never caches the API. A new deploy waits for «Оновити» in the snackbar «Доступна
  нова версія». It shows the API's push messages and opens their page on a tap.
- `index.html` has `noindex` and `robots.txt` disallows everything.
- `public/staticwebapp.config.json` sends unknown paths to `index.html` on Azure Static Web Apps and serves
  `/service-worker.js`, `/index.html` and `/site.webmanifest` with `no-cache`; other static hosts ignore it.
- UI text is Ukrainian (ADR-0038, one locale in `src/platform/client/locale.ts`); screens are designed for a phone first. Look, theme and layout: [design rules](../rules/design.md).

## Design decisions

Choices that shape only this part of the system. Decisions that cross modules or are hard to reverse are
[architecture decision records](../adr/README.md).

### The home page shows one section summary at a time, picked from a registry

*Decided 2026-11-26; was ADR-0047 before the ADR log was trimmed on 2026-12-01.*

The old sheet had a «Сводка» tab: incomes, expenses, result, savings jar, limits, who spent what and top categories. The
Expenses pages are lists without totals, and the owners asked for that summary on the home page, with a switcher that
later also shows to-dos and every other section. Features never import each other
([ADR-0030](../adr/0030-feature-folders-checked-in-ci.md)).

**Options weighed:**

- A. A switcher over a registry `summary-sections.ts`; each summary is a folder in `features/home` with its own `*-api.ts`; the open one in `?s=` (chosen): small label maps duplicated
- B. All summaries stacked on one page: 6 requests per open
- C. Each section exports its summary component: features import each other
- D. One backend endpoint for the whole dashboard: a module that reads every module

**Decision:**

- `/` shows one section's summary, picked with a `ToggleButtonGroup` under the title; the open one is `?s=expenses`;
  a missing or unknown key opens the first built summary.
- The registry `features/home/page/summary-sections.ts` holds key, label, icon and component (or `null`, shown
  disabled «скоро»).
- A summary lives in the home feature and reads its data through its own `*-api.ts`; the few labels and formatters it
  needs are duplicated rather than imported.
- A month summary uses the same `?year=&month=` params as the section pages.
- The Expenses summary reproduces «Сводка» without «План / Факт / Прогноз» (added later as the forecast).

**Consequences:**

- **Better:** one request per home page; a link opens the same summary and month.
- **Worse / accepted cost:** small label maps exist twice, covered by both features' tests; the old «Скоро» cards are
  gone, the home page links only to service pages for phones.

**Revisit when:**

- The family wants several summaries visible at once (then a backend dashboard endpoint, option D).

### To-dos are a list grouped by day, with quick add, an optimistic done tick and steps saved at once

*Decided 2026-11-26; was ADR-0050 before the ADR log was trimmed on 2026-12-01.*

The «Справи» section replaces the to-do tabs of the old sheet and its bot. Tasks are short, added and ticked many times
a day from a phone, often on a weak connection. A task has optional steps and notes; on the backend every change moves
the task's version, but step writes need no `If-Match`, so quick ticks never conflict
([ADR-0022](../adr/0022-todos-module-model.md)). Unlike Expenses, a task list has no month; it is read by due date.

**Options weighed:**

- A. List grouped by due day, a quick-add field on top, an optimistic done tick with «Скасувати», steps saved at once in the dialog (chosen): rollback on a failed tick
- B. The Expenses pattern: every add and tick through a dialog: too slow for many small tasks
- C. A flat list sorted by priority: the due day is hidden

**Decision:**

- `/todos` shows active tasks with a heading per day: «Прострочено», «Сьогодні», «Завтра», one heading per later due
  day, «Без терміну» last; inside a group the API's order (priority, date, creation). "Today" is the date in
  `Europe/Kyiv`. `/todos/archive` lists done and cancelled tasks grouped by completion day, with «Повернути».
  `/todos/settings` (the gear) holds the categories.
- Filters `?who=&category=&q=` and a date filter `?when=&from=&to=` live in the URL; the search writes the URL 300 ms
  after typing stops. Each member's view also shows shared tasks.
- Quick add: Enter adds a task for the chosen person, normal priority, no date, with an `Idempotency-Key` renewed after
  each success (the same title added twice on purpose is two tasks).
- The done tick is optimistic: the row leaves every cached list at once, a «Готово · Скасувати» snackbar shows; a
  failure puts rows back and says why. «Скасувати» waits for the tick, reads the task again and restores the status.
- The task dialog edits every field; steps of an existing task save at once and the dialog follows the task's query, so
  «Зберегти» uses the new version. A 409 reloads the task into the form.
- The home page gets the to-dos summary: counts per person, done in the last week, «На сьогодні» focus list.

**Consequences:**

- **Better:** adding and ticking take one tap; a lost answer never creates a second task.
- **Worse / accepted cost:** a short rollback when a tick fails; the feature keeps its own small list states and snackbar
  because features never import each other.

**Revisit when:**

- Tasks get reminders or repeats ([ADR-0022](../adr/0022-todos-module-model.md)).

### A deep link opens one record through a query parameter on its list (`?gift=<id>`)

*Decided 2026-11-26; was ADR-0052 before the ADR log was trimmed on 2026-12-01.*

The Telegram bot reminds the giver two weeks before a gift's «купити до» date and links to the gift; a to-do made from a
gift links there too. The site has no page per gift: gifts are rows of a list edited in a dialog, and the list state is
in the URL. A link must land on the one gift, from a phone, without a new route.

**Options weighed:**

- A. `/gifts?gift=<id>`: the list opens that record's dialog, then removes the parameter with `replace` (chosen): the record must be in the loaded list
- B. A detail route `/gifts/:id`: a new page and request for each record type
- C. Link only to the list: the person searches for the gift

**Decision:**

- The list page reads `?gift=<id>`, waits for its data, opens the edit dialog and removes the parameter with `replace`.
- A link that lands on the wrong tab moves to the tab holding the record (`/gifts` → `/gifts/archive?gift=<id>`); a
  missing record is dropped with a short message.
- The decision is a pure, tested function (`resolveGiftLink`); the hook wires it to the router.
- Other features and the bot link by plain path.

**Consequences:**

- **Better:** every link source works the same way, with no new route and no extra request.
- **Worse / accepted cost:** the record must be in the loaded list; a paged list (to-dos) needs a read by id first.

**Revisit when:**

- A paged section needs deep links (add a read by id, keep the same parameter style).

### Pages start on the signed-in person; switching by hand stays

*Decided 2026-11-27; was ADR-0069 before the ADR log was trimmed on 2026-12-01.*

Since sign-in the app knows who is using it, and the API says which member it is (`person` on `GET /api/identity/me`,
[ADR-0039](../adr/0039-allowlist-position-says-who-the-member-is.md)). Three places still asked by hand: Shopping «Я» (per
device in `localStorage`), the to-do filter «Кому» (`?who=`) and the gift filter «Для кого» (`?recipient=`). The owner
asked that each page start on whoever signed in and that switching by hand stays. Features never import each other.

**Options weighed:**

- A. `useSignedInPerson()` in `platform/client/member-api.ts`; URL param wins, default is the signed-in person, «Усі» writes `all` (chosen): a link without the param opens differently per member
- B. Keep the manual choice per device
- C. Store the default in the identity feature and import it: features import each other

**Decision:**

- `src/platform/client/member-api.ts`: `useCurrentMember()` (key `['identity','me']`, never stale during a session) and
  `useSignedInPerson()`.
- Shopping «Я»: a hand-picked person is kept in `sessionStorage` per signed-in e-mail; otherwise the signed-in person.
- Todos «Кому» and Gifts «Для кого»: the URL wins; without it the list shows the signed-in person; «Усі» and «Скинути
  фільтр» write `who=all` / `recipient=all`. Deep links resolve against the whole list.
- A profile page (`/profile`, from the avatar) shows the member, who they are, their Telegram chat and «Вийти».

**Consequences:**

- **Better:** each person opens on their own items; quick adds start on that person.
- **Worse / accepted cost:** a link that must show everyone carries `all`; the old `localStorage` key is no longer read
  and left in place.

**Revisit when:**

- The family grows past two named people.

### «Про нас» is a section of its own with person tabs, «про мене» first

*Decided 2026-11-27; was ADR-0070 before the ADR log was trimmed on 2026-12-01.*

The owner asked for notes about each other as a separate page and backend module, where each member can look at notes
about themselves, about the partner, or everything. The site knows which member is signed in. The phone's bottom bar
holds five sections.

**Options weighed:**

- A. Tabs relative to the signed-in member («Про мене», «Про <партнера>», «Усі») in the URL; cards grouped by category; quick add on top (chosen)
- B. Tabs by fixed person names: each member starts on the wrong tab half the time
- C. One list with a person filter only: an extra tap to see «me»

**Decision:**

- Feature `src/features/notes`, section `/notes` «Про нас»; on a phone it is reached from «Ще»
  ([Design rules](../rules/design.md#the-phones-bottom-bar-ends-with-ще-a-sheet-with-every-other-page)).
- Tabs in the URL are relative to the signed-in member: «Про мене» (default), «Про <партнера>» by name, «Усі». A member
  without a person sees the two names and «Усі».
- Cards grouped by category, one statement each, with a coloured kind mark; filters (kind, category, words) live in the
  URL and stay across tabs. Quick add creates a note about the tab's person; the dialog edits everything.

**Consequences:**

- **Better:** the same link shows each member their own notes; adding takes one line.
- **Worse / accepted cost:** relative tabs need the signed-in person; a guest sees fixed names.

**Revisit when:**

- Private notes or a third person are wanted.

### A limit change says from which month it applies

*Decided 2026-11-27; was ADR-0071 before the ADR log was trimmed on 2026-12-01.*

The API keeps each limit's amount by the month it starts in ([Expenses design decisions](../modules/expenses.md#limit-amounts-are-kept-by-the-period-they-start-in-so-a-change-never-rewrites-the-past)). A new
amount of a category limit or the monthly limit must be able to start this month, next month or from a past month,
while a rename or a change of the savings goal must not touch the history. The settings page must not become a history
editor.

**Options weighed:**

- A. One month field «Діє з» (default: this month in Kyiv), sent only when the amount or month changed (chosen): a past month rewrites that month (the hint says so)
- B. A history editor with every step: a large screen for a rare action
- C. Every change applies from the current month, no field: cannot plan next month's limit

**Decision:**

- Editing an amount shows «Діє з», defaulting to the current month in Kyiv. The request carries its first day only when
  the amount differs from the one in force or the month was moved; the API replaces every step from that period on.
  Creating a limit has no such field.
- The page shows the step in force, the amount before it and the next change saved ahead as captions; the full list
  stays in the API.
- The month is `YYYY-MM` text in the form, converted in the request mappers; the default-month and earlier-step helpers
  are pure and unit-tested.

**Consequences:**

- **Better:** a rename or a savings goal save never touches the past or a change saved ahead; next month's limit can be
  planned.
- **Worse / accepted cost:** picking a past month rewrites that month on purpose.
- **Follow-up work:** a full history view, if ever needed, can be built on the same `amounts` field.

**Revisit when:**

- The family asks to see or edit the whole history of a limit.
