# 2026-11-28 · Проектирование БД (Task 003 — Draft, вторая ревизия)

- Обновлён `.agent-context/general/05-database-design.md` по итогам второго раунда ревью:
  1. Добавлены общие guard-блокировки (`Doctors` → `Services` → `Bookings`) до чтения изменяемого состояния и interleaving бронирование vs редактирование расписания.
  2. Доработана сквозная идемпотентность: проверка `ConfirmationHoldToken` до Redis, rollback + re-read при `SQL 2601/2627` и неизменяемый `OriginalPayloadHash` (устойчивый к reschedule).
  3. Дополнен псевдокод rescheduling (валидация, `RowVersion`, `DoctorId ASC`, self-exclusion `Id <> @BookingId`, откат); явно указано, что сортировка ID не устраняет deadlock полностью.
  4. Предложена HMAC-схема для истёкшего `holdToken`; поправка к `ADR-003` и TOCTOU-окно оставлены в статусе `BLOCKED / PENDING APPROVAL`.
  5. Восстановлены dev-фикстуры календаря, JSON-формат `GET /api/slots`, однозначные правила edge cases (рекомендован `503` при падении Redis как `PROPOSED`) и регрессионные сценарии в матрице верификации.
- `Task 003` остаётся `IN_PROGRESS`; `Task 004` — `TODO`.
