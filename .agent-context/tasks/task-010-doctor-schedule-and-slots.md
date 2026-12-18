# Task 010 · График врачей и расчёт свободных окон (декомпозиция Task 004)

- **Статус:** `DONE` (18 декабря 2026, [проверено на SQL Server 19 декабря](../logs/2026-12-19-main-sync.md))
- **Зависимости:** `task-004-vertical-slice-slots.md`, [модель расписания](../general/07-schedule-model.md), ADR-009–012.
- **Границы:** график врачей, кабинеты, исключения и расчёт свободных окон без бронирования и Redis hold (они идут следующими этапами).

## Цель

Разбить крупную постановку `task-004` на независимые проверяемые шаги: от хранения недельного расписания и исключений до расчёта доступных 15-минутных начал и управления графиком администратором.

## Подзадачи

### 10.1 · Структура недельного расписания (`DONE`)
- Сущности `DoctorScheduleVersion` и `DoctorWeeklySchedule`, EF-конфигурации (`date`, `tinyint`, `time(0)`, CHECK периода/дня/часов, FK `Restrict`, индексы), `AppDbContext`, миграция `20261218084613_AddDoctorWeeklySchedules`.

### 10.2 · Исключения по датам (`DONE`)
- Сущности `DoctorScheduleException` и `DoctorScheduleExceptionInterval`.
- EF-конфигурации: `UNIQUE (DoctorId, LocalDate)`, `Reason nvarchar(500) NULL`, `time(0)` и CHECK `EndLocalTime > StartLocalTime`, FK `Restrict` для `Doctor` и `Room`, `Cascade` для дочерних интервалов исключения.
- Миграция `20261218090610_AddDoctorScheduleExceptions`.

### 10.3 · Расчёт итогового графика дня и `GET /api/slots` (`DONE`)
- `SlotAvailabilityService` и `SlotsController` (`GET /api/slots?serviceId=&date=&doctorId=`), `RoomCatalogService` и `RoomsController` (`GET /api/rooms`).
- Локальная дата `Asia/Novosibirsk` (`UTC+7`), приоритет исключения над недельной версией (пустое = выходной; с интервалами = разовая смена даже без недельной версии), проверка активности услуги/врача/кабинета и норматива `DoctorServices.DurationMinutes`, шаг 15 минут с полным вхождением в непрерывный интервал.

### 10.4 · API управления графиком и смена кабинета на дату (`DONE`)
- `ScheduleManagementService` и `SchedulesController`:
  - `GET/POST /api/doctors/{doctorId}/schedules/versions` — запрет пересекающихся периодов версий, смен одного врача и назначений одного кабинета.
  - `GET/PUT /api/doctors/{doctorId}/schedules/exceptions` — атомарное сохранение исключения и интервалов с проверкой кабинетов по итоговому графику даты.
  - `POST /api/doctors/{doctorId}/schedules/room-transfer` — предпросмотр (`confirm: false`) и подтверждённый перенос (`confirm: true` с обязательным `previewToken`, TTL 5 минут) на выбранную дату через исключение с сохранением остальных интервалов дня (`AffectedBookingsCount = 0` до появления `Bookings`).

### 10.5 · Seed-данные и постоянные проверки (`DONE`)
- Миграция `20261218090830_SeedClinicScheduleData`: 4 активных кабинета, 5 врачей, 9 связей `DoctorServices`, 5 версий недельного графика и рабочие интервалы без пересечений по кабинетам.
- Расширены `backend/tests/integration.mjs` и `backend/tests/README.md` (сценарии комнат, слотов, выходного, разовой смены, конфликтов 409 и переноса кабинета).

Управление расписанием требует `[Authorize(Policy = "Staff")]`. В Development для локального доступа используется bearer-токен из `StaffAccess:DevelopmentToken`. Для других режимов требуется подключить источник учётных записей Staff. Просроченный или устаревший предпросмотр возвращает 409.
