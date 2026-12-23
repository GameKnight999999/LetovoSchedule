# LetovoSchedule (TimesceduleLetovo)

Поле |	Значение
--- | ---
Аудитория |	ученики 7–11 классов школы Летово и их родители
Проблема одной фразой |	нигде нет нормального расписания **всех** событий за год
Доказательства |	<img width="697" height="491" alt="image" src="https://github.com/user-attachments/assets/4c88cfdd-0c4b-45fd-bb90-7f2495b4d6f9" /><img width="705" height="393" alt="image" src="https://github.com/user-attachments/assets/c7579f1c-23eb-4932-ba11-bdbaa4c959cd" /><img width="659" height="369" alt="image" src="https://github.com/user-attachments/assets/9441b968-eb27-43e7-9741-09b67ce61887" />
Как решают сейчас |	постеры по школе; информация на экранах; посты в инсайд
Наше решение (MVP) |	просмотр всех общешкольных событий
Как поймём, что получилось |	трекеры посещаемости сайтов (Яндекс.Метрика)

## Веб-приложение

Blazor Web App (.NET 11, Interactive Server) + PostgreSQL + EF Core.

### Возможности

- Главная страница (`/`) — таблица мероприятий из БД: дата и время, название (`Title`), описание (`Description`). Доступна всем без входа.
- Меню в левом верхнем углу:
  - «Расписание» — главная страница;
  - «Обратная связь» (`/feedback`) — форма обратной связи, сообщения сохраняются в БД;
  - «Добавить мероприятие» (`/events/add`) — только для пользователей с ролью `Admin`;
  - вход/регистрация или профиль/выход для авторизованных пользователей.
- Аутентификация и роли — ASP.NET Core Identity (страницы `/Account/Login`, `/Account/Register` и т.д.).

### Настройка и запуск

1. Установите PostgreSQL и создайте базу и пользователя (пример):

   ```sql
   CREATE USER letovoschedule WITH PASSWORD 'letovoschedule';
   CREATE DATABASE letovoschedule OWNER letovoschedule;
   ```

2. При необходимости измените строку подключения `ConnectionStrings:DefaultConnection` в
   `LetovoSchedule/appsettings.json` или переопределите её переменной окружения
   `ConnectionStrings__DefaultConnection` / через user-secrets.

3. Запустите приложение:

   ```bash
   dotnet run --project LetovoSchedule
   ```

   При старте автоматически применяются миграции EF Core, создаётся роль `Admin`,
   учётная запись администратора и несколько демонстрационных мероприятий
   (если таблица `Events` пуста).

4. Откройте http://localhost:5102 (или `http://<IP-сервера>:5102` с другого компьютера).
   Приложение слушает все интерфейсы (`0.0.0.0:5102`) и учитывает заголовки
   `X-Forwarded-*` от обратного прокси, поэтому редиректы не ведут на `localhost`.
   Порт можно переопределить через `--urls` или `ASPNETCORE_URLS`.

### Администратор по умолчанию

- Email: `admin@letovoschedule.local`
- Пароль: `Admin123!`

Учётные данные можно переопределить через конфигурацию `SeedAdmin:Email` и
`SeedAdmin:Password` (например, в `appsettings.Development.json` или user-secrets).

### Миграции

```bash
dotnet tool restore
dotnet tool run dotnet-ef migrations add <Name> --project LetovoSchedule --output-dir Data/Migrations
```

### Что добавлено (уровень 7)

- **Сервисный слой и формы** (`LetovoSchedule/Services/`, `LetovoSchedule/Models/`):
  `IEventService`/`EventService`, `IFeedbackService`/`FeedbackService` — вся бизнес-логика
  и проверки прав через `IAuthorizationService` (политики в `LetovoSchedule/Authorization/Policies.cs`),
  страницы `.razor` не работают с `DbContext` напрямую. Отдельные модели форм
  `EventFormModel` и `FeedbackFormModel`.
- **Модель данных**: сущность `EventRegistration` (запись на мероприятие), FK, CHECK- и
  UNIQUE-ограничения, индексы, оптимистическая блокировка через `xmin` (`Version`).
  Миграция `UpgradeLevel7`. Обоснование индексов и планы `EXPLAIN ANALYZE` — в
  `docs/explain-analyze.md`.
- **Функции MVP**: живой поиск и фильтр «Все / Предстоящие / Прошедшие» на главной,
  запись/отмена записи на мероприятие, редактирование мероприятия (`/events/{id}/edit`),
  «Мои обращения» и удаление своих сообщений, Minimal API (`/api/events`, `/api/feedback`)
  поверх сервисов.
- **Тесты** (`LetovoSchedule.Tests/`): unit-тесты валидации/политик (`Unit/`, 18 тестов,
  проходят без БД и Docker) и интеграционные тесты на Testcontainers PostgreSQL
  (`Integration/`: сервисы с реальной БД, гонки, ограничения БД, HTTP-слой через
  `WebApplicationFactory`). Запуск:
  ```bash
  dotnet test LetovoSchedule.Tests/LetovoSchedule.Tests.csproj
  ```
  Для интеграционных тестов нужен запущенный Docker (образ `postgres:16-alpine`).
- **Docker**: `Dockerfile`, `docker-compose.yml` (приложение + PostgreSQL с healthcheck),
  `.env.example` — `docker compose up --build`, сайт на http://localhost:5102.
- **CI**: `.github/workflows/ci.yml` — restore, build и тесты на каждый push/PR.
- **Безопасность**: роли `Admin`/`User`, политики `AdminOnly` и `OwnerOrAdmin`
  (владение ресурсом в сервисах — защита от IDOR), проверка прав до запросов в БД,
  пароль БД/админа переопределяется переменными окружения (`POSTGRES_PASSWORD`,
  `SEED_ADMIN_EMAIL`, `SEED_ADMIN_PASSWORD`, `ConnectionStrings__DefaultConnection`,
  `SeedAdmin__Email`, `SeedAdmin__Password`).

> Примечание: реальные интервью, опросы и тестирование MVP на пользователях нужно
> оформить отдельно (README, раздел с доказательствами); код и тесты к этому готовы.
