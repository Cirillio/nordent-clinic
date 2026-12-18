# База данных NORDENT

## Схема в main

[Контекст EF Core](../../backend/Nordent.Api/Data/AppDbContext.cs) содержит восемь прикладных таблиц. Источник точных типов и ограничений — [конфигурации](../../backend/Nordent.Api/Data/Configurations) и [цепочка миграций](../../backend/Nordent.Api/Data/Migrations).

| Таблицы | Что хранится |
|---|---|
| Services, Doctors, Rooms | Каталог, врачи и кабинеты с признаком активности |
| DoctorServices | Уникальная пара врача и услуги с положительной длительностью, кратной 15 минутам |
| DoctorScheduleVersions | Врач и период действия недельного шаблона |
| DoctorWeeklySchedules | Версия, день недели, местные часы и кабинет |
| DoctorScheduleExceptions | Одна замена на врача и местную дату, причина до 500 символов |
| DoctorScheduleExceptionIntervals | Интервалы замены с кабинетом. При удалении исключения удаляются его интервалы |

После CreateServices, SeedServices, AddDoctors и AddRooms идут три миграции от 18 декабря.

1. `20261218084613_AddDoctorWeeklySchedules`
2. `20261218090610_AddDoctorScheduleExceptions`
3. `20261218090830_SeedClinicScheduleData`

На чистой базе получается шесть услуг, пять врачей, девять нормативов, четыре кабинета и пять версий. Для существующей БД сначала сверяют таблицы и `__EFMigrationsHistory`. Варианты миграций от 8 и 15 декабря для этих же таблиц были локальным экспериментом.

## Открытые решения

Для Bookings нужны связи с врачом, кабинетом и услугой, собственные UTC-границы, снимок длительности, статус и доступ пациента. Предстоит выбрать хранение контактов и повторов операций, индексы для проверки пересечений и общий порядок блокировок. Для Staff нужны учётные записи и управление сессиями. [План работ](../tasks/roadmap.md)

<details>
<summary>История проектирования до Task 010 · ранний словарь, варианты транзакций и матрица испытаний</summary>

Ниже сохранены исходные гипотезы для ревью. Разделы про DoctorScheduleOverrides, исходные статусы, seed, просроченный hold и контракт слотов устарели. Приоритет имеют [ADR](03-architecture-decisions.md) и [актуальная модель графика](07-schedule-model.md).

### Согласованные правила · 2 декабря 2026

Дополнение от 7 декабря к ADR-010: при смене кабинета с действующими приёмами администратор предварительно видит их и подтверждает перенос; доступность кабинета на весь интервал повторно проверяется, назначение и RoomId затронутых приёмов сохраняются атомарно. При конфликте ничего не меняется. Реализация и доказательство конкурентной безопасности ещё не спроектированы; уведомления не согласованы.

Для исключений по ADR-012 приняты DoctorScheduleExceptions (врач, уникальная для него дата, причина) и дочерние DoctorScheduleExceptionIntervals (часы и кабинет). Отсутствие исключения оставляет обычный день действующей версии; наличие полностью заменяет его интервалами исключения, а пустой набор закрывает день. Сохранение выполняется единым изменением. Старый словарь DoctorScheduleOverrides с IsDayOff ниже пока не согласован с этой принятой структурой и не должен переноситься в миграции без переработки.

Дополнение ADR-012: приняты версии DoctorScheduleVersions с периодом действия по местным датам [from, to), где to может отсутствовать, и дочерние интервалы DoctorWeeklySchedules. Периоды версий одного врача не пересекаются; будущая версия не изменяет старую до даты перехода. Черновик таблиц ниже пока не отражает эту структуру и не является готовой схемой для миграций.

ADR-012 выбирает повторяющийся недельный график врача с часами/кабинетом и исключениями на конкретные даты. Модель только из отдельных дат не выбрана. Наличие WeeklySchedules/Overrides в этом черновике не означает утверждения их текущей структуры: нужно согласовать период действия, точное применение исключений, кабинеты и защиту изменения графика с существующими приёмами.

ADR-011 задаёт норматив длительности на DoctorServices. Публичный диапазон до выбора врача носит справочный характер, а расписание рассчитывается по точному нормативу выбранной пары. Текущие таблицы/DTO и словарь ниже ещё не приведены к этому решению: Services.DurationMinutes относится к реализованному учебному каталогу. При доработке схемы нужно определить миграцию нормативов, единственный источник длительности для новых записей и снимок длительности в Bookings. Обязательное ручное согласование каждой заявки не входит в выбранный основной сценарий.

ADR-009 фиксирует бизнес-правила независимо от непринятой схемы ниже: рабочие интервалы каждого врача настраивает администратор; начала с шагом 15 минут вычисляются, а не хранятся как свободные слоты. Bookings хранит DoctorId и собственные StartAtUtc/EndAtUtc без зависимости границ от строки графика. Проверяются полное вхождение в рабочий интервал и точные пересечения [start, end).

Изменение графика, оставляющее действующие приёмы вне рабочих часов, отклоняется целиком со списком конфликтующих записей. Существующие приёмы не меняются автоматически; сначала требуется их отдельный перенос/отмена. Это правило требуется учитывать при доработке протокола конкурентности всех writers. Принятие правила не подтверждает корректность приведённых ниже guard-lock, идемпотентности и других предложений.

---

## 1. Допущения, текущее состояние и противоречия в источниках

### Фактический статус · 29 ноября 2026
- Реализован только минимальный учебный каталог: Service, AppDbContext, ServiceConfiguration, CreateServices/SeedServices, ServiceCatalogService и два GET в ServicesController. Поля фактической Service и SQL отличаются от полной предлагаемой схемы ниже. См. [06-current-state.md](./06-current-state.md).
- Каталог заполнен через InsertData отдельной миграции; HasData не используется. Разделы о семи таблицах, сидировании врачей, расписании и hold остаются проектными предложениями, а не описанием работающего backend.
- Полная схема не принята. Результаты прошлых ревью и оставшиеся вопросы — в актуальной сводке; HMAC и другие поправки к ADR-003 не утверждены. Ни наличие guard-lock в псевдокоде, ни матрица ожидаемых результатов не являются выполненной проверкой гонок.
- Текущий `/health` не проверяет реальную доступность MS SQL и Redis.

### Выявленные противоречия в документах
1. **Роли сотрудников:** исходная Task 002 описывала три активные роли; 29 ноября её текст согласован с продуктовой спецификацией и ADR-006. В MVP активна единая роль Staff (Receptionist), Doctor/Manager зарезервированы для Post-MVP.
2. **Статусы визита (`task-002` vs `04-product-spec.md`):** в `task-002` / Post-MVP фигурируют `Completed` и `NoShow`. В MVP нет интерфейса врача и сценария закрытия визита, поэтому в MVP-переходах эти статусы не используются (зарезервированы в `enum` на будущее).
3. **Истёкший `holdToken` (`ADR-003`):** ADR требует принимать истёкший `holdToken`, если интервал в БД свободен, но не определяет проверку подлинности истёкшего токена и защиту от чужого живого `hold` в Redis. Статус гарантии: **`BLOCKED / PENDING APPROVAL`** (см. раздел 5).
4. **Лимиты памяти MS SQL (`ADR-004` vs `docker-compose.yml`):** в `docker-compose.yml` не задан `mem_limit` для контейнера `mssql`, хотя `ADR-004` требует учитывать ограничение ~2 ГБ RAM.

---

## 2. Доменная модель, EF Core политики и персистентность

### Канонические имена и ключевые решения
- **`Bookings` вместо `Appointments`:** соответствует терминологии `ADR-003`, `task-004` и публичному коду `ND-XXXXXX`.
- **Генерируемая доступность вместо таблицы `ScheduleSlots`:** свободные 15-минутные окна вычисляются на лету из `DoctorWeeklySchedules` + `DoctorScheduleOverrides` за вычетом активных `Bookings` и живых ключей `hold` в Redis.
- **Кейсы `Before/After`:** в MVP остаются статическим/контентным слоем фронтенда без таблиц в БД.
- **Анонимные пациенты (Contact Snapshot):** контактные данные (`PatientName`, `PatientPhoneNormalized`, `ConsentGivenAtUtc`) сохраняются как снимок непосредственно в `Bookings`.
- **Кабинеты:** прежнее предложение не учитывать их в MVP отклонено принятым ADR-010. Room содержит Id, Name, IsActive; недельный интервал связан с версией графика и кабинетом. Booking хранит собственный RoomId, зафиксированный при создании. Четыре одноместных кабинета ограничивают одновременные приёмы четырьмя. ER-диаграмма и словарь ниже пока не отражают кабинеты и требуют переработки; способ изменения назначения с существующими бронями ещё не определён.

### Политики маппинга EF Core
- **Первичные ключи:** `Guid` (`uniqueidentifier`), генерируются в приложении (`Guid.NewGuid()`) для новых записей и заданы детерминированно для сидов.
- **Дата и время:** `StartAtUtc`, `EndAtUtc`, `ConsentGivenAtUtc`, `CreatedAtUtc`, `UpdatedAtUtc` → `datetime2(3)` с value converter (`DateTimeKind.Utc`); `LocalDate` → `DateOnly` (`date`); `StartLocalTime` / `EndLocalTime` → `TimeOnly` (`time(0)`).
- **Перечисления (`enum`):** `BookingStatus` и `StaffRole` хранятся как `tinyint` (`byte`).
- **Деньги:** `Price`, `PriceSnapshot` → `decimal(10,2)`.
- **Оптимистичная конкурентность:** `Bookings.RowVersion` → `byte[]` с `.IsRowVersion()`.

### ER-диаграмма

```mermaid
erDiagram
    Services ||--o{ DoctorServices : "выполняется"
    Doctors ||--o{ DoctorServices : "оказывает"
    Doctors ||--o{ DoctorWeeklySchedules : "имеет шаблон"
    Doctors ||--o{ DoctorScheduleOverrides : "имеет исключения"
    Doctors ||--o{ Bookings : "принимает"
    Services ||--o{ Bookings : "определяет длительность и цену"
    StaffUsers ||--o{ Bookings : "создаёт/меняет (опционально)"

    Bookings {
        uniqueidentifier Id PK
        varchar BookingCode UK
        uniqueidentifier ConfirmationHoldToken UK
        binary OriginalPayloadHash
        uniqueidentifier DoctorId FK
        uniqueidentifier ServiceId FK
        uniqueidentifier StaffUserId FK
        datetime2 StartAtUtc
        datetime2 EndAtUtc
        tinyint Status
        rowversion RowVersion
    }
```

### Data Dictionary (MS SQL Server + EF Core)

#### 1. `Services`
| Колонка | SQL-тип | Null | Default / Ограничения | CLR-тип | Назначение |
|---|---|---|---|---|---|
| `Id` | `uniqueidentifier` | NO | `PK` | `Guid` | Детерминированный ID |
| `Slug` | `nvarchar(100)` | NO | `UNIQUE` | `string` | URL-идентификатор |
| `Name` | `nvarchar(200)` | NO | — | `string` | Название услуги |
| `Description` | `nvarchar(1000)` | YES | — | `string?` | Краткое описание |
| `Price` | `decimal(10,2)` | NO | `CHECK (Price >= 0)` | `decimal` | Базовая или стартовая цена |
| `IsStartingPrice` | `bit` | NO | `0` | `bool` | `true` → «от X ₽» |
| `DurationMinutes` | `int` | NO | `CHECK (DurationMinutes > 0 AND DurationMinutes % 15 = 0)` | `int` | Кратно 15 мин |
| `SortOrder` | `int` | NO | `0` | `int` | Порядок в каталоге |
| `IsActive` | `bit` | NO | `1` | `bool` | Мягкое скрытие |
| `CreatedAtUtc` | `datetime2(3)` | NO | `SYSUTCDATETIME()` | `DateTime` | Аудит |
| `UpdatedAtUtc` | `datetime2(3)` | NO | `SYSUTCDATETIME()` | `DateTime` | Аудит |

#### 2. `Doctors`
| Колонка | SQL-тип | Null | Default / Ограничения | CLR-тип | Назначение |
|---|---|---|---|---|---|
| `Id` | `uniqueidentifier` | NO | `PK` | `Guid` | Детерминированный ID |
| `Slug` | `nvarchar(100)` | NO | `UNIQUE` | `string` | URL-идентификатор |
| `FullName` | `nvarchar(200)` | NO | — | `string` | ФИО врача |
| `Specialty` | `nvarchar(200)` | NO | — | `string` | Специализация |
| `Bio` | `nvarchar(1000)` | YES | — | `string?` | Краткое описание |
| `PhotoUrl` | `nvarchar(500)` | YES | — | `string?` | Фото |
| `IsActive` | `bit` | NO | `1` | `bool` | Доступность для записи |
| `CreatedAtUtc` | `datetime2(3)` | NO | `SYSUTCDATETIME()` | `DateTime` | Аудит |
| `UpdatedAtUtc` | `datetime2(3)` | NO | `SYSUTCDATETIME()` | `DateTime` | Аудит |

#### 3. `DoctorServices` (связь M:N)
- `DoctorId` (`uniqueidentifier`, `PK, FK -> Doctors(Id) ON DELETE CASCADE`)
- `ServiceId` (`uniqueidentifier`, `PK, FK -> Services(Id) ON DELETE CASCADE`)

#### 4. `DoctorWeeklySchedules`
| Колонка | SQL-тип | Null | Default / Ограничения | CLR-тип |
|---|---|---|---|---|
| `Id` | `uniqueidentifier` | NO | `PK` | `Guid` |
| `DoctorId` | `uniqueidentifier` | NO | `FK -> Doctors(Id) ON DELETE CASCADE` | `Guid` |
| `DayOfWeek` | `tinyint` | NO | `CHECK (DayOfWeek BETWEEN 1 AND 7)` | `byte` |
| `StartLocalTime` | `time(0)` | NO | — | `TimeOnly` |
| `EndLocalTime` | `time(0)` | NO | `CHECK (EndLocalTime > StartLocalTime)` | `TimeOnly` |

- Индекс: `IX_DoctorWeeklySchedules_Doctor_Day (DoctorId, DayOfWeek)`.

#### 5. `DoctorScheduleOverrides`
| Колонка | SQL-тип | Null | Default / Ограничения | CLR-тип |
|---|---|---|---|---|
| `Id` | `uniqueidentifier` | NO | `PK` | `Guid` |
| `DoctorId` | `uniqueidentifier` | NO | `FK -> Doctors(Id) ON DELETE CASCADE` | `Guid` |
| `LocalDate` | `date` | NO | — | `DateOnly` |
| `IsDayOff` | `bit` | NO | `0` | `bool` |
| `StartLocalTime` | `time(0)` | YES | `CK_DoctorScheduleOverrides_Interval` | `TimeOnly?` |
| `EndLocalTime` | `time(0)` | YES | `CK_DoctorScheduleOverrides_Interval` | `TimeOnly?` |
| `Reason` | `nvarchar(200)` | YES | — | `string?` |

- **Корректный `CHECK` (с учётом SQL `NULL`):**
  ```sql
  CONSTRAINT CK_DoctorScheduleOverrides_Interval CHECK (
      (IsDayOff = 1 AND StartLocalTime IS NULL AND EndLocalTime IS NULL)
      OR
      (IsDayOff = 0 AND StartLocalTime IS NOT NULL AND EndLocalTime IS NOT NULL AND EndLocalTime > StartLocalTime)
  )
  ```
- **Предотвращение пересечений и конфликтов `IsDayOff`:** выполняется в транзакции под guard-локом `Doctors WITH (UPDLOCK, HOLDLOCK)`: запрет добавления рабочего интервала при наличии `IsDayOff = 1` на ту же `LocalDate` (и наоборот), а также запрет `StartLocalTime < existing.EndLocalTime AND EndLocalTime > existing.StartLocalTime`.
- Индекс: `IX_DoctorScheduleOverrides_Doctor_Date (DoctorId, LocalDate)`.

#### 6. `Bookings`
| Колонка | SQL-тип | Null | Default / Ограничения | CLR-тип | Назначение |
|---|---|---|---|---|---|
| `Id` | `uniqueidentifier` | NO | `PK` | `Guid` | Внутренний PK |
| `BookingCode` | `varchar(9)` | NO | `UNIQUE` (`ND-XXXXXX`) | `string` | Публичный код |
| `ConfirmationHoldToken` | `uniqueidentifier` | YES | Filtered `UNIQUE` (`WHERE IS NOT NULL`) | `Guid?` | Ключ идемпотентности |
| `OriginalPayloadHash` | `binary(32)` | YES | — | `byte[]?` | SHA-256 исходного запроса (неизменяем при reschedule) |
| `DoctorId` | `uniqueidentifier` | NO | `FK -> Doctors(Id) ON DELETE NO ACTION` | `Guid` | Текущий врач |
| `ServiceId` | `uniqueidentifier` | NO | `FK -> Services(Id) ON DELETE NO ACTION` | `Guid` | Услуга |
| `StaffUserId` | `uniqueidentifier` | YES | `FK -> StaffUsers(Id) ON DELETE SET NULL` | `Guid?` | Сотрудник |
| `StartAtUtc` | `datetime2(3)` | NO | — | `DateTime` | Начало (UTC) |
| `EndAtUtc` | `datetime2(3)` | NO | `CHECK (EndAtUtc > StartAtUtc)` | `DateTime` | Конец (UTC) |
| `Status` | `tinyint` | NO | `1` (`PendingConfirmation`) | `BookingStatus` | Статус |
| `PatientName` | `nvarchar(150)` | NO | — | `string` | Имя пациента |
| `PatientPhoneNormalized` | `varchar(16)` | NO | — | `string` | `+7XXXXXXXXXX` |
| `Comment` | `nvarchar(500)` | YES | — | `string?` | Комментарий |
| `ConsentGivenAtUtc` | `datetime2(3)` | NO | — | `DateTime` | Согласие ПДн |
| `ConsentPolicyVersion` | `varchar(32)` | NO | `'v1'` | `string` | Версия политики |
| `ServiceNameSnapshot` | `nvarchar(200)` | NO | — | `string` | Снапшот названия |
| `PriceSnapshot` | `decimal(10,2)` | NO | — | `decimal` | Снапшот цены |
| `IsStartingPriceSnapshot` | `bit` | NO | — | `bool` | Снапшот `IsStartingPrice` |
| `DurationMinutesSnapshot` | `int` | NO | — | `int` | Снапшот длительности |
| `CreatedAtUtc` | `datetime2(3)` | NO | `SYSUTCDATETIME()` | `DateTime` | Создание |
| `UpdatedAtUtc` | `datetime2(3)` | NO | `SYSUTCDATETIME()` | `DateTime` | Обновление |
| `RowVersion` | `rowversion` | NO | — | `byte[]` | Оптимистичная конкурентность |

- **Индексы `Bookings`:**
  - `IX_Bookings_Doctor_Interval (DoctorId, StartAtUtc, EndAtUtc) INCLUDE (Status)`
  - `UX_Bookings_BookingCode (BookingCode)`
  - `UX_Bookings_ConfirmationHoldToken (ConfirmationHoldToken) WHERE ConfirmationHoldToken IS NOT NULL`
  - `IX_Bookings_StartAtUtc (StartAtUtc)`

#### 7. `StaffUsers`
| Колонка | SQL-тип | Null | Default / Ограничения | CLR-тип |
|---|---|---|---|---|
| `Id` | `uniqueidentifier` | NO | `PK` | `Guid` |
| `Login` | `nvarchar(100)` | NO | `UNIQUE` | `string` |
| `PasswordHash` | `nvarchar(500)` | NO | — | `string` |
| `FullName` | `nvarchar(150)` | NO | — | `string` |
| `Role` | `tinyint` | NO | `1` (`Receptionist`) | `StaffRole` |
| `IsActive` | `bit` | NO | `1` | `bool` |
| `CreatedAtUtc` | `datetime2(3)` | NO | `SYSUTCDATETIME()` | `DateTime` |

---

## 3. Календарь и доступность (`Asia/Novosibirsk` ↔ `UTC`)

- **Приоритет расписания:** при наличии записей в `DoctorScheduleOverrides` на `LocalDate`, шаблон `DoctorWeeklySchedules` для этого дня игнорируется.
- **Переход через границу суток UTC (`UTC+7`):** `2026-12-01` в Новосибирске = `[2026-11-30T17:00:00Z, 2026-12-01T17:00:00Z)`.
- **Полуоткрытые интервалы `[Start, End)`:** разрешают записи встык.
- **Однозначные правила edge cases для `GET /api/slots`:**
  - `date` в прошлом (`< today` в `Asia/Novosibirsk`) → **`400 Bad Request`**.
  - `date` за пределами горизонта (`> today + 30 дней`) → **`200 OK` с пустым массивом слотов**.
  - `serviceId` не найден или `IsActive = false` → **`404 Not Found`**.
  - `doctorId` передан, но врач не найден, `IsActive = false` или не связан с `serviceId` в `DoctorServices` → **`404 Not Found`**.
  - Текущая дата (`today`) → старты раньше `NowUtc + 60 мин` (lead time) исключаются.
  - **Redis недоступен** → **`503 Service Unavailable`** (`PROPOSED`, требует утверждения до Task 004).

---

## 4. Жизненный цикл бронирования и долговечная идемпотентность

### Таблица переходов статусов (`BookingStatus : byte`)
| Из статуса | В статус | Занимает слот? | Актор | Условие |
|---|---|---|---|---|
| *(новая)* | `PendingConfirmation (1)` | **Да** | Public / Staff | Нет пересечений в `Bookings` |
| *(новая)* | `Confirmed (2)` | **Да** | Staff | Ручная запись |
| `PendingConfirmation (1)` | `Confirmed (2)` | **Да** | Staff | Подтверждение |
| `PendingConfirmation (1)`, `Confirmed (2)` | `CancelledByPatient (3)` | Нет | Patient | `BookingCode` + `PatientPhoneNormalized` |
| `PendingConfirmation (1)`, `Confirmed (2)` | `CancelledByStaff (4)` | Нет | Staff | Отмена клиникой |
| `PendingConfirmation (1)`, `Confirmed (2)` | *(перенос)* | **Да** | Staff | `RowVersion` + `Id <> @BookingId` |
| `Completed (5)`, `NoShow (6)` | — | — | *Post-MVP* | Зарезервированы |

### Долговечная идемпотентность (End-to-End)
1. **Восстановление до Redis:** `POST /api/bookings` сначала ищет `Bookings` по `ConfirmationHoldToken` в SQL. Если запись уже закоммичена, Redis не опрашивается.
2. **Привязка к неизменяемым данным:** при создании сохраняется `OriginalPayloadHash = SHA256(DoctorId, ServiceId, StartAtUtc, EndAtUtc, PatientPhoneNormalized)`. При переносе брони (`reschedule`) `OriginalPayloadHash` **не меняется**. Повторный запрос сравнивается с `OriginalPayloadHash` и возвращает исходный результат (или `409 Conflict`, если хеш не совпал).
3. **Гонка двух параллельных повторов (оба изначально не находят запись):** оба входят в транзакцию; первый вставляет строку и коммитит, второй получает нарушение `UX_Bookings_ConfirmationHoldToken` (`SQL 2601/2627`), **откатывает транзакцию**, перечитывает закоммиченную строку по `ConfirmationHoldToken` и возвращает её (а не `409` по пересечению интервалов).
4. **Потеря ответа / сбой очистки Redis:** запись уже в SQL; повторный запрос клиента восстанавливает ответ по `ConfirmationHoldToken`, а ключи Redis истекают по `TTL = 300s`.

---

## 5. Единый протокол конкурентности и граница Redis (`ADR-003`)

### Общие guard-блокировки и порядок захвата
Чтобы исключить гонки между бронированием и изменением расписания/услуг/статуса активности, все писатели обязаны захватывать общие guard-блокировки **до** чтения изменяемого состояния в строгом порядке:
1. `Doctors` (`SELECT Id, IsActive FROM Doctors WITH (UPDLOCK, HOLDLOCK) WHERE Id IN (@DoctorIds) ORDER BY Id ASC`)
2. `Services` (`SELECT Id, IsActive, DurationMinutes, Price, IsStartingPrice, Name FROM Services WITH (UPDLOCK, HOLDLOCK) WHERE Id = @ServiceId`)
3. `Bookings` (`SELECT ... FROM Bookings WITH (UPDLOCK, HOLDLOCK) WHERE DoctorId = @DoctorId AND Status IN (1, 2) ...`)

#### Interleaving: Бронирование vs Редактирование расписания (закрытие дня)
- Поток A (`POST /api/bookings`) и Поток B (`POST /api/staff/schedule-overrides`, `IsDayOff = 1`) оба начинают с `SELECT ... FROM Doctors WITH (UPDLOCK, HOLDLOCK) WHERE Id = @DoctorId`.
- Поток B получает блокировку первым, проверяет активные `Bookings` и вставляет `IsDayOff = 1`, затем `COMMIT`.
- Поток A ждёт освобождения `Doctors(Id)`, затем читает уже обновлённый `DoctorScheduleOverrides`, видит `IsDayOff = 1` и возвращает `409 Conflict` вместо создания брони в закрытый день.

### Псевдокод транзакций

#### А. Публичное подтверждение `POST /api/bookings`
```text
1. Валидация DTO, нормализация телефона, вычисление OriginalPayloadHash.
2. Предварительный поиск в SQL: SELECT * FROM Bookings WHERE ConfirmationHoldToken = @HoldToken.
   Если найдена -> сверить OriginalPayloadHash -> вернуть 200 (или 409 при расхождении).
3. Проверить Redis по ключам квантов (если найден чужой живой hold -> 409 Conflict).
4. BEGIN TRANSACTION:
   a. Guard-лок Doctors WITH (UPDLOCK, HOLDLOCK) WHERE Id = @DoctorId.
   b. Guard-лок Services WITH (UPDLOCK, HOLDLOCK) WHERE Id = @ServiceId.
   c. Проверить Doctor.IsActive = 1, Service.IsActive = 1, DoctorServices.
   d. Проверить расписание (Overrides -> Weekly) на полное вхождение [StartAtUtc, EndAtUtc).
   e. SELECT TOP (1) Id FROM Bookings WITH (UPDLOCK, HOLDLOCK)
      WHERE DoctorId = @DoctorId AND Status IN (1, 2)
        AND StartAtUtc < @EndAtUtc AND EndAtUtc > @StartAtUtc;
      Если найдена -> ROLLBACK -> 409 Conflict.
   f. Сгенерировать BookingCode (до 5 попыток), INSERT Bookings (включая OriginalPayloadHash).
   g. COMMIT TRANSACTION.
   (При SQL 2601/2627 по UX_Bookings_ConfirmationHoldToken -> ROLLBACK -> перечитать по ConfirmationHoldToken -> вернуть 200/409.)
5. Удалить ключи Redis (Lua ownership check). Ошибка Redis не откатывает SQL.
```

#### Б. Перенос брони (Reschedule, Staff)
```text
1. Загрузить текущую бронь: SELECT * FROM Bookings WHERE Id = @BookingId.
   Если не найдена -> 404; если Status NOT IN (1, 2) -> 409; если RowVersion != @ExpectedRowVersion -> 409.
2. BEGIN TRANSACTION:
   a. Собрать уникальные DoctorIds = sort_asc({ CurrentDoctorId, TargetDoctorId }).
   b. Guard-лок Doctors WITH (UPDLOCK, HOLDLOCK) WHERE Id IN (@DoctorIds) ORDER BY Id ASC.
   c. Guard-лок Services WITH (UPDLOCK, HOLDLOCK) WHERE Id = @BookingServiceId.
   d. Проверить TargetDoctor.IsActive = 1, Service.IsActive = 1, DoctorServices(TargetDoctorId, ServiceId).
   e. Проверить расписание TargetDoctor на [NewStartAtUtc, NewEndAtUtc).
   f. SELECT TOP (1) Id FROM Bookings WITH (UPDLOCK, HOLDLOCK)
      WHERE DoctorId = @TargetDoctorId AND Status IN (1, 2)
        AND Id <> @BookingId -- self-exclusion
        AND StartAtUtc < @NewEndAtUtc AND EndAtUtc > @NewStartAtUtc;
      Если найдена -> ROLLBACK -> 409 Conflict.
   g. UPDATE Bookings SET DoctorId = @TargetDoctorId, StartAtUtc = @NewStartAtUtc,
      EndAtUtc = @NewEndAtUtc, UpdatedAtUtc = SYSUTCDATETIME()
      WHERE Id = @BookingId AND RowVersion = @ExpectedRowVersion;
      Если @@ROWCOUNT = 0 -> ROLLBACK -> 409 Conflict (DbUpdateConcurrencyException).
   h. COMMIT TRANSACTION.
```
- **Примечание о deadlock:** сортировка `DoctorId ASC` снижает вероятность deadlock при встречных переносах, но **не устраняет их полностью** (возможны эскалации блокировок и конкуренция по вторичным индексам), поэтому применяется `bounded retry` (до 2 повторов) **только** для `SQL 1205`.

### Формат Redis и пробел `ADR-003` (`BLOCKED / PENDING APPROVAL`)
- **Ключ:** `hold:doctor:{doctorId}:q:{yyyyMMddHHmm}` (UTC, шаг 15 мин), `TTL = 300s`.
- **Единый формат значения:**
  ```json
  {"token":"<uuid-v4>","doctorId":"<guid>","serviceId":"<guid>","startAtUtc":"2026-12-01T02:00:00Z","endAtUtc":"2026-12-01T03:00:00Z"}
  ```
- **Рекомендация по пробелу `ADR-003` (`BLOCKED / PENDING APPROVAL`):** отказаться от приёма произвольного истёкшего `holdToken`. Сделать `holdToken` **HMAC-подписанным** (`uuid.hmac(uuid, doctorId, serviceId, startAtUtc, endAtUtc, exp)`), чтобы криптографически проверять его подлинность после истечения TTL в Redis. При этом между проверкой чужого живого `hold` в Redis и `COMMIT` в SQL остаётся TOCTOU-окно — до утверждения поправки к `ADR-003` эта гарантия остаётся **`BLOCKED / PENDING APPROVAL`**.

---

## 6. Сиды, фикстуры и контракт `GET /api/slots` (Task 004)

### Повторяемый механизм сидирования
- Справочники (`Services`, `Doctors`, `DoctorServices`, `DoctorWeeklySchedules`) имеют детерминированные `Guid` и применяются идемпотентно через EF Core `HasData` в миграции (либо `DbSeeder` в `Development` с проверкой существования по `Id`).

### 6 услуг и 5 врачей (Dev Seed)
- **Услуги (`11111111-...-01..06`):** `3d-diagnostics` (`2500.00`, `false`, `60м`), `veneers-aesthetics` (`45000.00`, `true`, `90м`), `implantation-surgery` (`52000.00`, `true`, `90м`), `aligners-orthodontics` (`180000.00`, `true`, `45м`), `microscope-endodontics` (`14500.00`, `true`, `60м`), `gbt-hygiene` (`7900.00`, `false`, `45м`).
- **Врачи (`22222222-...-01..05`):** Ковалёв А.С. (1, 2), Соколова М.В. (1, 3), Морозов Д.А. (1, 5), Волкова Е.П. (1, 4), Крылова А.И. (6).
- **Фикстура расписания (dev-only):** Пн–Пт `09:00–13:00` и `14:00–19:00` (`Asia/Novosibirsk`), Сб `10:00–16:00`, Вс — выходной.
- **Фикстура Redis (dev-only):** установка ключей `hold:doctor:{id}:q:{yyyyMMddHHmm}` через `redis-cli` с указанным JSON и `EX 300`.
- **Миграция Task 004:** включает все 7 таблиц (с пустой `StaffUsers` без auth-эндпоинтов), чтобы `Bookings.StaffUserId` FK был валиден с первой миграции.

### Контракт `GET /api/slots` (`200 OK`)
```json
{
  "date": "2026-12-01",
  "timezone": "Asia/Novosibirsk",
  "serviceId": "11111111-1111-1111-1111-111111111101",
  "durationMinutes": 60,
  "doctors": [
    {
      "doctorId": "22222222-2222-2222-2222-222222222201",
      "fullName": "Ковалёв Алексей Сергеевич",
      "slots": [
        {
          "startAtUtc": "2026-12-01T02:00:00Z",
          "endAtUtc": "2026-12-01T03:00:00Z",
          "startLocal": "09:00",
          "endLocal": "10:00"
        }
      ]
    }
  ]
}
```

---

## 7. Открытые решения и матрица верификации

### Открытые решения
| Вопрос | Рекомендация | Влияние | Блокирует Task 004? |
|---|---|---|---|
| `GET /api/slots` при падении Redis | **`503 Service Unavailable`** (`PROPOSED`) | Исключает показ залоченных слотов | **Да** |
| Поправка к `ADR-003` (истёкший токен) | HMAC-токен (`BLOCKED / PENDING APPROVAL`) | Подлинность истёкшего токена | Нет |
| Горизонт / lead time / хранение ПДн | `30` дней / `60` мин / уточнить по 152-ФЗ | Границы выдачи и ретеншн | Нет |

### Матрица верификации (включая регрессии по пп. 1–4)
| Сценарий | Ожидаемый результат |
|---|---|
| Длительность `45/60/90` мин, перерывы, выходной | Шаг 15 мин; последний старт `12:15`/`12:00`/`11:30`; `IsDayOff=1` → пусто |
| `IsDayOff = 0` с `EndLocalTime = NULL` | Отклонено `CK_DoctorScheduleOverrides_Interval` |
| Пересекающиеся интервалы / конфликт `IsDayOff` | Отклонено транзакционной проверкой под guard-локом `Doctors` |
| Бронирование vs закрытие дня (`Doctors` guard-лок) | Сериализация на `Doctors(Id)`; бронь не создаётся в закрытый день |
| Конкурентные повторы `POST /api/bookings` (оба не нашли запись) | Второй получает `2601/2627`, откатывается, перечитывает и возвращает `200` |
| Повтор `POST /api/bookings` после переноса брони | Проверка по неизменяемому `OriginalPayloadHash` возвращает исходный результат |
| Перенос с self-exclusion и `RowVersion` | `Id <> @BookingId` разрешает сдвиг; устаревший `RowVersion` → `409`; откат сохраняет исходную бронь |
| Гонка `10:00–11:00` vs `10:30–11:15` / `Staff` vs `Patient` | `UPDLOCK, HOLDLOCK` сериализует; одна бронь коммитится, вторая `409` |
| `GET /api/slots` при падении Redis / граница `UTC+7` | `503` (если утверждено); выборка `[2026-11-30T17:00Z, 2026-12-01T17:00Z)` |
| Изменение цены/длительности услуги | Существующие `Bookings` сохраняют `*Snapshot` |

</details>
