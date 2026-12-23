# Обоснование индексов: EXPLAIN ANALYZE

Запрос главной страницы: все мероприятия, отсортированные по дате (`ORDER BY "StartsAt"`),
плюс фильтр «Предстоящие» (`WHERE "StartsAt" >= now`). Такой запрос выполняет
`EventService.GetEventsAsync`.

Чтобы измерить пользу индекса `IX_Events_StartsAt`, в локальной тестовой базе
внутри транзакции (с последующим `ROLLBACK`) были созданы 50 000 мероприятий,
выполнен `ANALYZE`, затем снят план запроса с индексом и без него
(`SET enable_indexscan = off; SET enable_bitmapscan = off`).

## С индексом `IX_Events_StartsAt`

```text
Limit  (cost=0.29..1.37 rows=20 width=32) (actual time=0.006..0.008 rows=20.00 loops=1)
  ->  Index Scan using "IX_Events_StartsAt" on "Events"  (cost=0.29..2712.34 rows=50003 width=32) (actual time=0.005..0.007 rows=20.00 loops=1)
        Index Searches: 1
Buffers: shared hit=3
Planning Time: 0.092 ms
Execution Time: 0.015 ms
```

Итого: **0.015 мс**, прочитано **3 буфера**, PostgreSQL берёт первые 20 записей
из индекса и не читает таблицу целиком.

## Без индекса (принудительный Seq Scan + сортировка)

```text
Limit  (cost=2693.59..2693.64 rows=20 width=32) (actual time=3.828..3.829 rows=20.00 loops=1)
  ->  Sort  (cost=2693.59..2818.60 rows=50003 width=32) (actual time=3.828..3.828 rows=20.00 loops=1)
        Sort Key: "StartsAt"
        Sort Method: top-N heapsort  Memory: 26kB
        Buffers: shared hit=863
        ->  Seq Scan on "Events"  (cost=0.00..1363.03 rows=50003 width=32) (actual time=0.004..2.041 rows=50003.00 loops=1)
Planning Time: 0.020 ms
Execution Time: 3.834 ms
```

Итого: **3.834 мс**, прочитано **863 буфера** — в ~250 раз больше страниц и в ~250 раз
медленнее уже на 50 тыс. строк. На масштабе школы (сотни мероприятий в год)
разница меньше, но индекс стоит копейки и защищает от деградации при росте данных.

## Фильтр «Предстоящие»

```text
Index Scan using "IX_Events_StartsAt" on "Events"  (cost=0.29..1844.18 rows=32451 width=32) (actual time=0.005..1.811 rows=32457.00 loops=1)
  Index Cond: ("StartsAt" >= '2029-01-01 00:00:00'::timestamp without time zone)
  Index Searches: 1
Buffers: shared hit=652
Planning Time: 0.058 ms
Execution Time: 2.297 ms
```

Фильтр по дате использует тот же индекс `IX_Events_StartsAt` как Index Scan.

## Остальные индексы и ограничения

| Объект | Зачем |
| --- | --- |
| `UX_EventRegistrations_Event_User` (UNIQUE `EventId, UserId`) | Запрещает дублирующую запись на мероприятие; защищает от гонки при одновременных нажатиях «Записаться» (сервис ловит `23505` и считает запись успешной). |
| `UX_Events_School_Title_StartsAt` (частичный UNIQUE `Title, StartsAt` WHERE `Scope = 0`) | Запрещает дубли школьных мероприятий; при нарушении сервис возвращает «Мероприятие с таким названием и датой уже существует». |
| `UX_Events_Personal_Owner_Title_StartsAt` (частичный UNIQUE `OwnerUserId, Title, StartsAt` WHERE `Scope = 1`) | Личные события уникальны только внутри владельца — разные пользователи могут иметь одинаковые личные записи. |
| `IX_EventRegistrations_UserId` | Выборка записей пользователя. |
| `IX_Events_OwnerUserId` | Поиск мероприятий владельца (FK + права на личные события). |
| `IX_Feedbacks_AuthorUserId`, `IX_Feedbacks_CreatedAt` | «Мои обращения» и сортировка обращений по дате. |
| `CK_Events_Title_NotEmpty`, `CK_Events_Description_NotEmpty`, `CK_Events_Title_Length`, `CK_Events_Scope_Valid` | CHECK-ограничения БД: пустые/слишком длинные значения и неверный тип события не попадут в базу даже в обход сервиса. |
| `CK_Feedbacks_Message_NotEmpty` | То же для обратной связи. |
| FK `FK_Events_AspNetUsers_OwnerUserId` (`ON DELETE RESTRICT`) | Владелец мероприятия должен существовать; пользователя с мероприятиями нельзя удалить. |
| FK `FK_EventRegistrations_*` (`ON DELETE CASCADE`) | Записи удаляются вместе с мероприятием или пользователем. |

Защита от потерянных обновлений: для `ScheduleEvent.Version` используется
системный столбец `xmin` PostgreSQL (`IsRowVersion()`), EF Core добавляет
`WHERE xmin = @old` при UPDATE и бросает `DbUpdateConcurrencyException`,
которое сервис превращает в «Мероприятие уже изменено другим пользователем».
