# Task 008 · Проектирование сценариев Patient и Staff

- **Статус:** `DRAFT / НА РЕВЬЮ` · постановка и черновик подготовлены; решения ещё не утверждены.
- **Результат:** черновик `.agent-context/general/08-staff-patient-flows.md` для архитектурного и продуктового ревью.
- **Зависимости** · [Спецификация](../general/04-product-spec.md), [ADR](../general/03-architecture-decisions.md), [расписание](../general/07-schedule-model.md).
- **Смежные темы:** жизненный цикл и статусы бронирования и SQL/Redis concurrency разрабатываются отдельными параллельными задачами. Не выдавать локальные допущения по этим темам за согласованные решения; явно передавать им открытые вопросы.

## Права и повторы · 19 декабря

[Матрица Task 012](task-012-booking-rules.md) связывает действия с состоянием визита. Пациент получает код и видит «Ожидает подтверждения». Проверка и повтор отмены требуют код и телефон. После подтверждения администратором пациент видит подтверждённый визит и может отменить его до начала.

Для Staff предложены немедленное подтверждение записи по звонку, сохранение статуса при переносе и ограничение изменений началом визита. При конфликте интерфейс перечитывает состояние и показывает актуальные время и статус. Смена кабинета касается выбранной даты. Изменение списка затронутых записей требует нового предпросмотра по ADR-010.

## Objective

Design reviewable MVP patient and staff user journeys, access boundaries, API contract requirements, and UI states. The deliverable is a design document, not implementation. Distinguish already accepted product rules from recommendations, unresolved decisions, and assumptions. Give one reasoned recommendation per unresolved decision, with its impact and the work it blocks.

## Context to read

Read the repository `AGENTS.md`, `.agent-context/rules/working-mode.md`, `code-and-architecture.md`, `design-and-ui.md`, `.agent-context/general/01-business-concept.md`, `03-architecture-decisions.md`, `04-product-spec.md`, `06-current-state.md`, `07-schedule-model.md`, `.agent-context/tasks/roadmap.md`, Task 003 and Task 004. Inspect current backend/frontend only to distinguish actual behavior from planned behavior. Resolve paths relative to `/home/cirillio/web/nordent-clinic`.

The MVP serves anonymous patients and Staff. Catalog, schedule management and schedule-based slots exist. Use DoctorServices for slot duration. See the current-state document for the implemented HTTP surface and Development access.

## Required design work

### Patient

1. Describe service → doctor → local date/time → hold → contact/consent → booking code and pending status → Staff confirmation; show exact user-visible meaning of the code, how the patient retrieves status and cancels using **code plus normalized phone**, and the behavior when an item disappears or becomes inactive during the flow. Define which screen is responsible for which input and which server response; do not require patient registration or replace self-booking with a callback.
2. Address `Price` / `IsStartingPrice`, indicative duration before choosing a doctor, and exact doctor/service duration afterwards. Specify local Novosibirsk date presentation versus UTC API instants and rechecking availability at confirmation. State how missing or ambiguous duration data behaves without inventing values.
3. For each screen and operation provide loading/skeleton, empty, success, conflict `409`, network/service failure `503`, validation, cancellation and retry states as applicable. Cover expiry timer, expired/foreign hold, lost response and duplicate submission. Preserve ADR-003 as accepted text while identifying its unresolved expiry/authenticity/race issues; coordinate proposed behavior with the concurrency task instead of asserting a new ADR.
4. Specify privacy-preserving status/cancellation UX: avoid leaking whether code or phone was wrong; consider URL/history/log exposure, rate limiting, browser refresh and repeated requests. Define what data can be shown after successful verification, and avoid turning the booking code alone into authorization. Avoid storing sensitive information in client storage by default; propose session handling if needed.

### Staff

5. Describe login, logout and session expiration, plus the boundaries of authorized Staff requests. Compare suitable cookie/session and bearer-token approaches for this Nuxt + ASP.NET Core deployment and recommend one; label authentication, CSRF/CORS, password hashing, throttling, account creation/recovery and session revocation decisions as proposals until accepted. Never seed real credentials or embed secrets in a design example.
6. Define daily booking worklist and manual creation, confirmation, rescheduling and cancellation; management of services, doctors, doctor-service duration, rooms, recurring schedule versions and exceptions. Specify actor, inputs, displayed result and unhappy path. Exact lifecycle statuses and occupancy belong to the booking task: identify dependencies and use neutral placeholders, not invented final transitions.
7. Include accepted schedule/room requirements: no conflicting room/doctor assignments; changing hours that strand active appointments is rejected with an actionable list; changing an assigned room can preview affected appointments, require confirmation, recheck availability and commit the assignment and affected bookings atomically. Apply room transfer to the selected local date only. Treat permanent schedule changes as a separate operation. Neither silently cancel appointments nor assert that preview itself reserves a room. Describe stale preview and concurrent changes as refresh/retry scenarios; detailed locking belongs to the concurrency task.
8. For deactivation and editing of doctor/service/doctor-service/room propose policies for existing and future bookings, historical snapshots, who may perform the action and what conflicts staff see. Do not assume deletion, automatic cancellation or data loss. Keep distinct the reference data currently implemented and planned extensions.

### Contracts and accessibility

9. Provide a compact operation inventory: actor/authentication, HTTP method and proposed path, request inputs, response/status codes and ownership/dependencies. Existing implemented paths and actual statuses must be marked separately from proposed paths. Specify idempotency/retry semantics only as proposals to be reconciled with the other tasks. Avoid exposing personal data in URLs and logs. Include pagination/filtering only where a use case needs it.
10. Specify validation boundaries: Zod/Regle as frontend contract per project rules, independent server validation, accessible field error association, `Skeleton`, `Empty`, `409`, `503`, focus/keyboard and reduced-motion behavior. Show distinct loading versus empty versus failure. No fake buttons or promises of final starting-price amounts.
11. Explicitly record unresolved consent wording/version, retention/deletion and patient notifications (whether, when, channels, failures). Interfaces for notification channels are a possible future design, not an accepted delivery mechanism. Do not make legal compliance claims or invent retention periods; flag the need for qualified review where applicable.

## Deliverables and scope

- Create `.agent-context/general/08-staff-patient-flows.md` in Russian, marked `DRAFT / awaiting review`. Include: source of truth and current implementation; actor matrix; numbered user flows and state/error matrix; staff auth recommendation/tradeoffs; API inventory; privacy/access and validation boundaries; accessibility; handoff dependencies to booking lifecycle and SQL/Redis design; open decisions table (recommendation, owner/impact and implementation blocker); prioritised implementation slices and reviewable acceptance scenarios.
- Use explicit source links inside the repo; accepted rules must be traceable to ADR/spec. Address conflicts by flagging them, not silently overriding them. Document proposed values as proposed, particularly timeouts/cutoffs, `503` behavior, cancellation policy and duration display.
- Deliver documentation only. Do not change implementation, schemas, ADRs, another agent's document, dependencies or unrelated working-tree files. Do not commit/push or mark tasks complete. Coordinate document changes only through the parent; user approval and architectural acceptance remain separate.
- In the handoff, list changed file, key recommendations, unresolved decisions and dependencies, and checks actually performed. A verification plan is not a passed test. Update task status or central roadmap/log only if explicitly assigned by the parent; otherwise parent owns integration.

## Acceptance criteria

- Every MVP Patient and Staff flow has a concrete entry, authorized actor, success result, expected error/recovery and data-handling boundary, including empty and stale/conflict states.
- Staff login design has a recommended approach and explicit tradeoffs; no unauthorized role or patient account is introduced.
- Room transfer, schedule conflict and cancellation preserve existing bookings and require atomicity at the correct boundary; no race-safety claim is made without a verified protocol.
- ADR-003 expiry behavior and code-plus-phone requirements remain explicit; cross-agent disagreements and unresolved product choices are visible.
- API inventory separates implemented from proposed operations, and does not leak credentials or personal data through URLs/logs.
- Document is reviewable in Russian, its source links resolve, and completion is not confused with user approval or implementation.
