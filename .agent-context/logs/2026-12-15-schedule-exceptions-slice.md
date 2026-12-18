# 2026-12-15 · Исключения графика и расчёт начал приёмов

Добавлены сущности DoctorScheduleException и DoctorScheduleExceptionInterval, EF-конфигурации и миграция AddDoctorScheduleExceptions. Уникальный индекс `(DoctorId, LocalDate)` допускает одно исключение врача на местную дату; FK с Restrict связывают исключение с врачом, интервал — с исключением и кабинетом; CHECK запрещает `EndLocalTime <= StartLocalTime`; время хранится как `time(0)`. Reason ограничен 500 символами и необязателен. Восстановлен namespace `Nordent.Api.Entities` в Service.cs; несвязанные изменения frontend/nuxt.config.ts не тронуты.

Добавлен прикладной `ScheduleAvailabilityService` с методом по `doctorId`, `serviceId` и местной дате клиники, зарегистрированный scoped. Публичные маршруты и контроллеры не добавлялись. Логика по ADR-012: исключение заменяет весь день, без интервалов закрывает день, заполненное исключение открывает смену даже без недельной версии; без исключения используется недельная версия, где `ValidFrom <= date < ValidTo` (NULL — без конца), день недели 1=понедельник…7=воскресенье. Проверяются активность врача и услуги, наличие связи DoctorServices и активность кабинета; длительность берётся из DoctorServices.DurationMinutes. Рабочие часы интерпретируются в Asia/Novosibirsk, результат — начало/конец в UTC и RoomId. Приём должен целиком помещаться в один непрерывный интервал.

Допущение для открытого выравнивания сетки: начала идут с шагом 15 минут от начала каждого рабочего интервала, поэтому у неокруглённых границ сохраняется их смещение; отдельного округления к :00/:15/:30/:45 нет. Фикстуры проверок используют только границы, кратные 15 минутам. Финальное решение о глобальной сетке остаётся открытым.

Проверки:

- `DOTNET_ROLL_FORWARD=Major dotnet build backend/Nordent.Api/Nordent.Api.csproj --nologo` — Build succeeded, 0 Warning(s), 0 Error(s).
- `DOTNET_ROLL_FORWARD=Major dotnet build backend/tests/ScheduleChecks/ScheduleChecks.csproj --nologo` — Build succeeded, 0 Warning(s), 0 Error(s).
- `DOTNET_ROLL_FORWARD=Major dotnet tool run dotnet-ef migrations has-pending-model-changes --project backend/Nordent.Api --startup-project backend/Nordent.Api` — `No changes have been made to the model since the last migration.`
- `DOTNET_ROLL_FORWARD=Major node backend/tests/integration.mjs` — `Schedule availability checks passed.` и `Catalog integration checks passed.` Скрипт создал одноразовую БД, дважды применил все миграции, проверил SQL-ограничения исключений и сценарии через `backend/tests/ScheduleChecks`: обычный день с перерывом, пустое исключение, замену часов и кабинета, разовую смену без версии, исключающий ValidTo, 45 минут с точным концом у границы интервала, длительность из связи врач–услуга, неактивных врача/услугу и отсутствие связи. Одноразовая БД удалена; основная NordentDb не изменялась.

Остаётся: API/CRUD недельного графика и исключений, проверки пересечений строк и конфликтов с действующими приёмами, атомарное сохранение исключения с интервалами, транзакционный протокол, расчёт слотов с существующими приёмами, бронирование, Redis и решение по выравниванию сетки. Task 003/004 не завершены. Коммит и push не выполнялись.
