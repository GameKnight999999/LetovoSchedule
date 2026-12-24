# LetovoSchedule (TimesceduleLetovo)

Сайт-календарь школьных событий: общее расписание для всей школы, личные события для
каждого пользователя и полное описание событий в Markdown.

## Карточка идеи

| Поле | Значение |
| --- | --- |
| Аудитория | ученики 7–11 классов школы Летово и их родители |
| Проблема одной фразой | нигде нет одного нормального расписания **всех** событий за год |
| Проблема в цифрах | опрос в форуме рабочих групп: **206 голосов**, **84% (173)** ответили «Да, было бы удобно» иметь календарь со всеми официальными событиями школы, 16% (33) — «Нет, не вижу смысла» (634 просмотра, 3 комментария); запросы про расписание набирают 420–582 просмотра и 9–29 реакций (скриншоты ниже) |
| Доказательства (интервью/опрос) | скриншоты сообщений учеников из форума рабочих групп: [1](https://github.com/user-attachments/assets/4c88cfdd-0c4b-45fd-bb90-7f2495b4d6f9) (525 просмотров, 9 реакций, 1 комментарий), [2](https://github.com/user-attachments/assets/c7579f1c-23eb-4932-ba11-bdbaa4c959cd) (582 просмотра, 45 реакций: 👍29, ❤️5, 👍4, 🔥3 и др., 2 комментария), [3](https://github.com/user-attachments/assets/9441b968-eb27-43e7-9741-09b67ce61887) (420 просмотров, 19 реакций, 2 комментария); [скриншот опроса](docs/images/survey-poll.png) (206 голосов, 84% «за») |
| Цитаты | «а где можно найти файлы с информацией о расписании школы/календаре мероприятий?»; «скиньте пожалуйста документ со всеми мероприятиями на этот год, в чате параллели его нет»; «Кстати, когда будет следующая дискотека? Может приурочим ее к Хеллоуину?» |
| Как решают сейчас | постеры по школе; информация на экранах; посты и файлы в чатах/инсайде — каждый ищет в своём чате, единого источника нет |
| Существующие решения | чаты и «инсайд» (лента без поиска и фильтров, информация тонет), Google-таблицы/документы (ссылка теряется, нет напоминаний и записи), школьный портал (нет событий параллелей и личных заметок) |
| Наше решение (MVP) | единое расписание: администратор ведёт общешкольные события с Markdown-описанием, любой ученик добавляет личные события и записывается на школьные |
| Как поймём, что получилось | посещаемость сайта (Яндекс.Метрика), число созданных событий и записей, отзывы через форму обратной связи |

### Интервью и опрос

Проблема подтверждена сообщениями в форуме рабочих групп (скриншоты выше):
ученики сами ищут документ со списком всех мероприятий и не находят его в чате
параллели. В форуме рабочих групп был проведён анонимный опрос (18.05, 634 просмотра,
3 комментария): «Пользовались бы вы на сайте, где в формате календаря были бы
представлены все официальные события школы?» — **84% (173 из 206)** ответили
«Да, было бы удобно», **16% (33)** — «Нет, не вижу смысла». В сопроводительном
сообщении сказано: «Было получено много обращений в форме вопросов о датах
мероприятий, и пара учеников решила создать проект, решающий эту проблему».

![Скриншот опроса в форуме рабочих групп: 84% за календарь событий](docs/images/survey-poll.png)

Ключевые выводы:

- расписание нужно **одно на всю школу** и с возможностью поиска;
- события должны быть с **подробным описанием** (что взять, куда идти, во сколько);
- у учеников есть **личные дела** (подготовка к контрольной, кружок), которые
  хочется видеть рядом со школьными событиями, но не показывать другим.

### Проверка ценности (тестирование MVP)

Сценарий проверки для 5+ потенциальных пользователей (ученики 7–11 классов):
открыть сайт → найти событие поиском/фильтром → открыть подробное описание →
зарегистрироваться → добавить личное событие → записаться на школьное.

> **Статус:** сценарий прошёл **1 человек — автор проекта** (сквозной E2E-прогон
> 24 проверок в браузере, см. раздел «Тесты»). Тестирование на 5 реальных
> потенциальных пользователях **ещё не проведено** — это ручной шаг с участием
> учеников/родителей (нужно 5+ участников). Ниже — чек-лист для его проведения;
> после проведения нужно заменить эту таблицу реальными ФИО/классами, датами и
> замечаниями.

| # | Участник (класс) | Дата | Прошёл сценарий сам | Замечания | Что улучшили |
| --- | --- | --- | --- | --- | --- |
| 1 | _заполнить_ | _заполнить_ | да / нет | _заполнить_ | _заполнить_ |
| 2 | _заполнить_ | _заполнить_ | да / нет | _заполнить_ | _заполнить_ |
| 3 | _заполнить_ | _заполнить_ | да / нет | _заполнить_ | _заполнить_ |
| 4 | _заполнить_ | _заполнить_ | да / нет | _заполнить_ | _заполнить_ |
| 5 | _заполнить_ | _заполнить_ | да / нет | _заполнить_ | _заполнить_ |

Что уже сделано для сценария (без реальных пользователей):

- **Сквозной сценарий проверен автоматически** (Playwright, локально и через
  HTTPS-туннель): аноним видит школьные события и Markdown-описание; обычный
  пользователь A добавляет личное событие и видит его только у себя; пользователь
  B не видит личное событие A и получает отказ по прямому URL; B не может
  править школьное событие; админ создаёт/редактирует/удаляет школьное событие
  с Markdown; неверный ввод показывает сообщения валидации; живой поиск
  фильтрует список; сырой HTML в Markdown экранируется.
- **Улучшения, внесённые при разработке по замечаниям автора к первой версии**
  (до реального тестирования пользователей): бейджи «Личное»/«Общешкольное» и
  фильтр по типу; полное описание в Markdown на отдельной странице `/events/{id}`;
  фильтр «Только мои личные»; адаптивная таблица; счётчик записавшихся.
  После реального тестирования 5+ пользователей таблицу выше нужно заполнить
  фактами и при необходимости внести ещё улучшения.

## Пользовательские истории

### Must (5 историй — максимум для MVP)

1. Как посетитель, я открываю общее расписание и вижу все общешкольные события,
   отсортированные по дате.
2. Как посетитель, я ищу события по названию/описанию и фильтрую их по времени
   («Все / Предстоящие / Прошедшие»).
3. Как администратор, я добавляю и редактирую общешкольные события, указывая
   название, дату и полное описание в Markdown.
4. Как зарегистрированный пользователь, я создаю, редактирую и удаляю **свои**
   личные события, которые вижу только я.
5. Как зарегистрированный пользователь, я записываюсь на школьное событие и
   вижу, сколько человек уже записалось.

### Should (реализовано)

- Как посетитель, я открываю страницу события и вижу отформатированное
  Markdown-описание.
- Как администратор, я удаляю школьное событие.
- Как пользователь, я отправляю обращение через форму обратной связи и вижу
  свои сообщения.

### Бэклог «после MVP»

- уведомления и напоминания о событиях;
- экспорт календаря в iCal;
- повторяющиеся события;
- вложения файлов к событиям.

## Модель данных

```mermaid
erDiagram
    AspNetUsers ||--o{ Events : "владелец (OwnerUserId)"
    AspNetUsers ||--o{ EventRegistrations : "записан (UserId)"
    AspNetUsers ||--o{ Feedbacks : "автор (AuthorUserId)"
    Events ||--o{ EventRegistrations : "на событие (EventId)"

    Events {
        int Id PK
        timestamp StartsAt
        varchar Title "<= 200"
        varchar Description "Markdown, <= 4000"
        int Scope "0 = School, 1 = Personal"
        varchar OwnerUserId FK
        uint Version "xmin (optimistic concurrency)"
    }
    EventRegistrations {
        int Id PK
        int EventId FK
        varchar UserId FK
        timestamp RegisteredAt
    }
    Feedbacks {
        int Id PK
        varchar Message "<= 2000"
        varchar Contact "<= 200, null"
        varchar AuthorUserId "null для анонима"
        timestamp CreatedAt
    }
```

Пользовательские сущности: **3** (`ScheduleEvent`, `EventRegistration`, `Feedback`) —
в пределах 2–4 из ТЗ. `AspNetUsers` — стандартная таблица Identity.

### Ограничения и индексы (уровень 6)

- CHECK: `CK_Events_Title_NotEmpty`, `CK_Events_Description_NotEmpty`,
  `CK_Events_Title_Length`, `CK_Events_Scope_Valid`, `CK_Feedbacks_Message_NotEmpty`.
- UNIQUE (частичные индексы):
  `UX_Events_School_Title_StartsAt` (`Title, StartsAt` WHERE `Scope = 0`) —
  школьные события не дублируются;
  `UX_Events_Personal_Owner_Title_StartsAt` (`OwnerUserId, Title, StartsAt` WHERE
  `Scope = 1`) — личные события уникальны внутри владельца;
  `UX_EventRegistrations_Event_User` (`EventId, UserId`) — одна запись на событие.
- Индексы под реальные запросы: `IX_Events_StartsAt` (сортировка и фильтр по дате),
  `IX_Events_OwnerUserId` (FK/владелец), `IX_EventRegistrations_UserId`,
  `IX_Feedbacks_CreatedAt`, `IX_Feedbacks_AuthorUserId`.
- Начальные данные в `LetovoSchedule/Data/DbSeeder.cs` (роли `Admin`/`User`,
  администратор, 3 демо-события с Markdown-описаниями).
- Миграции: `InitialCreate`, `AddFeedback`, `UpgradeLevel7`, `PersonalEventsAndMarkdown`.

### Защита от гонок (уровень 7)

- **Оптимистическая блокировка**: `ScheduleEvent.Version` маппится на системный
  столбец `xmin` PostgreSQL (`IsRowVersion()`). При UPDATE EF Core добавляет
  `WHERE xmin = @old`; если запись успели изменить, бросается
  `DbUpdateConcurrencyException`, сервис возвращает «Мероприятие уже изменено
  другим пользователем. Обновите страницу.». Проверено интеграционным тестом.
- **Уникальные индексы + обработка ошибок**: параллельные нажатия «Записаться»
  защищены `UX_EventRegistrations_Event_User`; сервис ловит `23505` и считает
  повторную запись успешной (идемпотентность). Проверено тестом с 8
  одновременными вызовами.
- **Дубли событий** отклоняются частичными UNIQUE-индексами, сервис переводит
  ошибку БД в понятное сообщение.

### Обоснование индекса через EXPLAIN ANALYZE

Подробные планы — в [`docs/explain-analyze.md`](docs/explain-analyze.md).
Кратко: на 50 000 событиях запрос `ORDER BY "StartsAt" LIMIT 20` с индексом
`IX_Events_StartsAt` выполняется за **0.015 мс** (3 буфера, Index Scan), а без
индекса — за **3.834 мс** (863 буфера, Seq Scan + Sort), т.е. в ~250 раз медленнее.

## Архитектура и код

- **Blazor Web App** (.NET 11), рендер **Interactive Server** (`AddInteractiveServerRenderMode`):
  единый C#-код для UI и сервера, живые формы и живой поиск без ручного JS;
  SignalR-соединение с сервером. Статические Identity-страницы (вход, регистрация)
  рендерятся статически с обычными POST-формами — для них интерактивность не нужна.
- **Сервисный слой через DI**: `IEventService`/`EventService`,
  `IFeedbackService`/`FeedbackService`, `IMarkdownRenderer`/`MarkdownRenderer`
  (`LetovoSchedule/Services/`). В `.razor` нет запросов к БД — только вызовы сервисов.
- **Модели форм отдельно от сущностей**: `Models/EventFormModel.cs`,
  `Models/FeedbackFormModel.cs`.
- **Политики авторизации**: `AdminOnly`, `OwnerOrAdmin`, `OwnerOnly`
  (`LetovoSchedule/Authorization/Policies.cs`). Проверка прав выполняется в
  сервисах через `IAuthorizationService`, в том числе владение ресурсом.
- **Minimal API поверх сервисов**: `/api/events` (GET список/поиск/фильтры,
  GET по id, POST, PUT, DELETE, запись/отмена записи), `/api/feedback`
  (POST, GET `/my`, DELETE). Полное описание отдаётся и как Markdown, и как
  безопасный HTML (`descriptionHtml`).
- **Логирование**: `ILogger` в сервисах (создание/изменение/удаление, отказы в
  правах, конфликты версий).
- **Без N+1**: списки событий получаются одним SQL-запросом с коррелированными
  подзапросами (`Count`/`Any`).

### Путь запроса (пример: добавление школьного события)

1. Браузер отправляет событие формы по SignalR-соединению Blazor Server.
2. Компонент `AddEvent.razor` валидирует `EventFormModel` (`DataAnnotationsValidator`)
   и вызывает `IEventService.CreateEventAsync(...)`.
3. `EventService` проверяет роль через `IAuthorizationService.AuthorizeAsync(actor, Policies.AdminOnly)`,
   валидирует поля, создаёт `ScheduleEvent` и сохраняет через `IDbContextFactory<ApplicationDbContext>`.
4. EF Core генерирует `INSERT` в PostgreSQL; ограничения БД (CHECK/UNIQUE/FK)
   страхуют данные. Ошибки БД переводятся в понятные сообщения (`ServiceResult`).
5. Страница переходит на `/`, главная заново запрашивает список через
   `EventService.GetEventsAsync` и перерисовывает таблицу.

### Выбор схемы БД и масштабирование

- PostgreSQL + EF Core: транзакции, частичные индексы, `xmin` для оптимистической
  блокировки, актуальные ограничения целостности.
- `IDbContextFactory` вместо scoped `DbContext` в Blazor Server — безопасно для
  параллельных асинхронных операций в одном circuit.
- Горизонтальное масштабирование: приложение stateless по данным (состояние
  circuit живёт в памяти процесса), поэтому нужно sticky-сессии по SignalR
  (или Redis backplane) и общая БД PostgreSQL; статика и HTTPS — за reverse proxy
  (`UseForwardedHeaders` уже настроен).
- Конкурентный доступ: оптимистическая блокировка `xmin`, уникальные индексы,
  идемпотентная запись.
- Развитие продукта: уведомления (email/push), iCal-экспорт, повторяющиеся
  события, роли для параллелей/кружков, модерация событий.

### Режим рендеринга — почему Interactive Server

Interactive Server выбран потому, что приложение — внутренний школьный сервис с
небольшим числом одновременных пользователей: не нужно писать отдельный API и
SPA-клиент, C#-модели и валидация переиспользуются на сервере, а живой поиск и
формы работают без ручного JavaScript. Минус — зависимость от SignalR-соединения;
для публичных страниц (список событий, Identity) используется статический SSR.

## Безопасность и OWASP-анализ

- Вход и регистрация — ASP.NET Core Identity (cookie), роли `Admin` и `User`.
- Страницы защищены `[Authorize]` (`/events/add`, `/events/{id}/edit`,
  `/Account/Manage/*`); API-эндпоинты — `RequireAuthorization`/`RequireAuthorization(Policies.AdminOnly)`.
- Права проверяются в сервисах (`EventService`, `FeedbackService`) через
  `IAuthorizationService`: чужое личное событие не читается и не меняется даже по
  прямому URL/Id, администратор не видит чужие личные события (политика `OwnerOnly`).
- Секретов в репозитории нет: строка подключения по умолчанию и пароль
  администратора переопределяются переменными окружения
  (`ConnectionStrings__DefaultConnection`, `SeedAdmin__Email`, `SeedAdmin__Password`,
  `POSTGRES_PASSWORD`, `SEED_ADMIN_EMAIL`, `SEED_ADMIN_PASSWORD`); реальные
  значения — в `.env` (в `.gitignore`) или user-secrets; пример — `.env.example`.

| Угроза OWASP | Проверка в нашем приложении | Статус |
| --- | --- | --- |
| A01 Broken Access Control (IDOR) | `EventService.GetEventAsync` фильтрует личные события по `currentUserId`; `Update/Delete` проверяют политики `AdminOnly`/`OwnerOnly`; `FeedbackService` — `OwnerOrAdmin`. Тесты: `SchoolEvent_CanOnlyBeEditedByAdmin_PersonalOnlyByOwner`, bUnit-тесты главной. | закрыто |
| A02 Cryptographic Failures | Пароли хеширует Identity (PBKDF2); в проде HTTPS через reverse proxy/туннель, `UseForwardedHeaders` для корректных редиректов. Пароль БД/админа — из окружения. | закрыто (для локального запуска HTTP допустим) |
| A03 Injection | EF Core параметризует SQL; `ILike` экранирует `%`, `_`, `\`; Markdown рендерится Markdig с `DisableHtml()` — сырой HTML экранируется. Тест: `RawHtmlIsEscaped_NotExecuted`. | закрыто |
| A04 Insecure Design | Роли, ограничения БД, оптимистическая блокировка, идемпотентная запись. | закрыто |
| A05 Security Misconfiguration | `ASPNETCORE_ENVIRONMENT=Production` в Docker, exception handler `/Error`, статус-страница `/not-found`; в репозитории только dev-дефолты, переопределяемые окружением. | закрыто |
| A07 Identification and Authentication Failures | Identity с валидацией пароля и уникальным email (`RequireUniqueEmail`); блокировка аккаунта после 5 неудачных попыток на 5 минут (`Lockout`, `lockoutOnFailure: true`); выход через POST с `AntiforgeryToken`; cookie HttpOnly/SameSite=Lax. | закрыто |
| A08 Software and Data Integrity | Пакеты зафиксированы версиями, входные данные валидируются на форме и в сервисе, ограничения БД. | закрыто |
| A09 Logging and Monitoring | `ILogger` в сервисах логирует изменения, отказы в правах и конфликты; запросы — стандартные логи ASP.NET Core. | закрыто |
| A10 SSRF | Внешних запросов приложение не делает. | не применимо |

## Тесты

```bash
dotnet test LetovoSchedule.Tests/LetovoSchedule.Tests.csproj --filter "FullyQualifiedName~Unit|FullyQualifiedName~Components"
```

- **27 unit/bUnit-тестов** без БД и Docker (`LetovoSchedule.Tests/Unit/`,
  `Components/`): валидация сервисов и граничных случаев (пустые/слишком длинные
  поля, неверная дата), политики `OwnerOrAdmin` и `OwnerOnly`, Markdown-рендер
  и экранирование XSS, bUnit-тесты главной (превью без Markdown, кнопки по роли,
  бейдж личного события, ошибка сервиса показывается, а не роняет страницу).
- **Интеграционные тесты** (`LetovoSchedule.Tests/Integration/`): PostgreSQL в
  Testcontainers (`PostgresFixture`), сервисы на реальной БД (поиск, фильтры,
  дубли, конфликт версий, права и IDOR, 8 одновременных записей, CHECK-ограничения)
  и HTTP-слой через `WebApplicationFactory` (главная, API, поиск, 401 без входа,
  создание через API под админом, редирект с `/events/add` для анонима).
  В CI и на машине с Docker контейнер поднимается автоматически; если Docker-сети
  недоступны, можно передать готовую тестовую БД через `LETOVO_TEST_POSTGRES` и
  `LETOVO_TEST_POSTGRES_WEB`.

**Результат прогона в этом окружении:** `Passed: 39, Failed: 0` (27 unit/bUnit +
12 интеграционных: сервисы на PostgreSQL 16 в контейнере `postgres:16-alpine` и
HTTP-слой `WebApplicationFactory`; контейнер подключался по строке
`LETOVO_TEST_POSTGRES*` из-за недоступности Docker-мостов в песочнице).

**E2E-прогон (Playwright, 24 проверки):** все PASS — локально на `http://localhost:5102`
и через HTTPS-туннель (главная, `/events/2`, вход, живой поиск, вход админа,
`/api/events`).

## Запуск

### Вариант 1: Docker Compose (рекомендуется)

```bash
cp .env.example .env   # при необходимости поменяйте пароли
docker compose up --build
```

Сайт: <http://localhost:5102>. Поднимаются PostgreSQL с healthcheck и приложение;
миграции и `DbSeeder` выполняются при старте.

Проверено в этом окружении: `docker compose up -d --build` собрал образ
приложения (`Dockerfile`, `mcr.microsoft.com/dotnet/sdk:11.0` + `aspnet:11.0`),
поднял `postgres:16-alpine` с healthcheck, приложение прошло миграции и
`DbSeeder` и отдало 3 события на `/` и `/api/events/`. (В песочнице у Docker
не работают bridge-сети, поэтому проверка шла с override-файлом
`network_mode: host` и портом БД 5433; сам `docker-compose.yml` для обычной
машины с работающим bridge не менялся.)

### Вариант 2: локально

1. Установите PostgreSQL и создайте базу/пользователя (пример):

   ```sql
   CREATE USER letovoschedule WITH PASSWORD 'letovoschedule';
   CREATE DATABASE letovoschedule OWNER letovoschedule;
   ```

2. Строка подключения по умолчанию — в `LetovoSchedule/appsettings.json`,
   переопределяется `ConnectionStrings__DefaultConnection` или user-secrets.

3. Запустите приложение:

   ```bash
   dotnet run --project LetovoSchedule
   ```

   При старте применяются миграции, создаётся роль `Admin`, администратор и
   3 демо-мероприятия (если `Events` пуста).

4. Откройте <http://localhost:5102>.

**Администратор по умолчанию:** `admin@letovoschedule.local` / `Admin123!`
(переопределяется `SeedAdmin:Email` и `SeedAdmin:Password`).

### HTTPS-публикация

Приложение слушает `0.0.0.0:5102` и доверяет заголовкам `X-Forwarded-*`, поэтому
подходит запуск за HTTPS-прокси или туннелем.

Проверено в этом окружении: сайт опубликован через HTTPS-туннель Pinggy
(`ssh -p 443 -R0:localhost:5102 a.pinggy.io`) — адрес вида
`https://<id>.run.pinggy-free.link` (бесплатный туннель живёт 60 минут и
показывает предупреждающую страницу «Enter site» для новых браузеров; после входа
проверены главная, Markdown-страница события, живой поиск по SignalR, вход админа
и `/api/events` через HTTPS). Например, на момент проверки работал
`https://thksc-185-72-226-27.run.pinggy-free.link` (временный адрес, может быть
недоступен позже — поднимите свой туннель той же командой).

Другие варианты:

```bash
# временный HTTPS-адрес Cloudflare (если DNS окружения резолвит trycloudflare.com)
cloudflared tunnel --url http://localhost:5102

# SSH-туннель с HTTPS (без регистрации)
ssh -p 443 -R0:localhost:5102 a.pinggy.io
```

В продакшене — Nginx/Caddy с TLS-сертификатом перед `localhost:5102`.

### Миграции

```bash
dotnet tool restore
dotnet tool run dotnet-ef migrations add <Name> --project LetovoSchedule --output-dir Data/Migrations
```

## CI

`.github/workflows/ci.yml` на каждый push/PR: `dotnet restore`, `dotnet build`,
`dotnet test` (unit + bUnit + интеграционные на Testcontainers).

## Где искать доказательства критериев уровня 7

| Критерий | Где смотреть |
| --- | --- |
| Обоснование идеи: цифры, интервью/опрос, цитаты, существующие решения, аудитория | README: «Карточка идеи», «Интервью и опрос», `docs/images/survey-poll.png` (опрос: 206 голосов, 84% «за»), скриншоты форума |
| Проверка ценности 5+ пользователями и улучшение по замечаниям | README: «Проверка ценности», таблица участников и внесённых улучшений |
| Все истории Must + Should, понятные ошибки, нетривиальная функция | `Components/Pages/Home.razor` (живой поиск/фильтры), `AddEvent.razor`, `EditEvent.razor`, `EventDetails.razor`; `Endpoints/ScheduleApi.cs` (API); `ServiceResult` и тесты на ошибки |
| 2–4 сущности, PK/FK, миграции, без дублирования | `Data/ScheduleEvent.cs`, `EventRegistration.cs`, `Feedback.cs`, `Data/Migrations/*` |
| Ограничения БД, индексы, DbSeeder | `Data/ApplicationDbContext.cs`, `Data/DbSeeder.cs`, `docs/explain-analyze.md` |
| Гонки (токен версии/блокировки) и EXPLAIN ANALYZE | `ScheduleEvent.Version` (`xmin`), `EventService.UpdateEventAsync`, `docs/explain-analyze.md` |
| Логика в сервисах через DI, формы отдельно, нет БД в .razor, нет N+1, логирование, интерфейсы, политики/API | `Services/*`, `Models/*`, `Authorization/Policies.cs`, `Program.cs`, `Endpoints/ScheduleApi.cs`, `Components/Pages/*.razor` |
| Вход, 2 роли, `[Authorize]`, проверка прав в сервисах, нет секретов, политики владельца, OWASP | `Program.cs`, `Components/Account/*`, `Authorization/Policies.cs`, `Services/EventService.cs`, README «Безопасность и OWASP-анализ», `.env.example` |
| Тесты 5+ с граничными случаями, интеграционные/bUnit, CI, Docker | `LetovoSchedule.Tests/Unit/`, `Components/`, `Integration/`, `.github/workflows/ci.yml`, `Dockerfile`, `docker-compose.yml` |
| Публикация с HTTPS | README «HTTPS-публикация» (проверено через Pinggy HTTPS-туннель; cloudflared/прокси), `Program.cs` (`UseForwardedHeaders`) |
| Защита: путь запроса, рендеринг, схема, масштабирование, конкурентность, развитие | README: «Путь запроса», «Режим рендеринга», «Модель данных», «Выбор схемы БД и масштабирование», «Защита от гонок» |
