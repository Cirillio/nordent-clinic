# Task 003 — Проектирование базы данных (MS SQL + EF Core)

- **Статус:** `IN_PROGRESS` · черновик [05-database-design.md](../general/05-database-design.md) требует доработки и повторного ревью; полная схема не принята.
- **Исполнитель:** Engineering Agent; архитектурное ревью и приёмка — отдельно.
- **Зависимости:** границы MVP из `general/04-product-spec.md`, ADR-001–007.
- **Следующая задача:** Task 004 начинается после утверждения проекта БД.

## Уточнение · 29 ноября 2026

После проектирования работа переведена в [учебный режим](../rules/working-mode.md). Отдельный [Task 005](./task-005-services-learning-slice.md) реализовал минимальную модель каталога, контекст, две миграции и HTTP-чтение услуг. Это не приёмка полной схемы из этой задачи. Перед будущим проектированием изучать [текущее состояние](../general/06-current-state.md); расширять существующие модель и миграции, не создавать их заново.

Открыты проверка общего протокола блокировок всех writers, конкурентных повторов подтверждения, исходного неизменяемого запроса/результата, переноса и правил истёкшего holdToken. Плановые сценарии в черновике не считать пройденными тестами.

Ниже сохранено задание агенту на английском с актуализированными исходными условиями. Документ результата оформляется на русском по конвенции проекта; идентификаторы и технические термины — на английском.

## Agent assignment

### Objective and boundaries

Design the MVP relational schema for MS SQL Server and its intended EF Core mapping. Produce a reviewable design, not an implementation. Resolve routine design choices with one justified recommendation; expose decisions requiring product input or an ADR change.

Do not create C# entities, AppDbContext, migrations, deployment scripts, endpoints, Redis Lua scripts, or frontend code. Do not install dependencies, migrate databases, commit, or push. Task 004 owns the first implementation slice.

### Read before designing

Resolve paths relative to `/home/cirillio/web/nordent-clinic`:

1. `AGENTS.md` and `.agent-context/rules/code-and-architecture.md`.
2. `.agent-context/general/01-business-concept.md`.
3. `.agent-context/general/03-architecture-decisions.md`.
4. `.agent-context/general/04-product-spec.md`.
5. `.agent-context/tasks/roadmap.md`, this task, and `task-004-vertical-slice-slots.md`.
6. Relevant decisions in `.agent-context/logs/`.
7. Existing `backend/`, `docker-compose.yml`, and `Makefile` to distinguish implemented behavior from plans.

Task 002 was synchronized with the current product spec on November 29: MVP has anonymous Patient and a unified Staff interface; StaffUsers.Role reserves Receptionist, Doctor, and Manager, with only Receptionist active in MVP. Report other contradictions; do not silently rewrite accepted ADRs or unrelated tasks.

The backend now contains the minimal Service entity, AppDbContext, ServiceConfiguration, CreateServices/SeedServices migrations, ServiceCatalogService, and ServicesController. Read 06-current-state.md before designing extensions. Doctors, schedules, bookings, and hold logic do not exist yet. The current health endpoint does not establish that SQL Server and Redis are healthy.

### Fixed constraints

- One clinic; calendar dates use Asia/Novosibirsk, persisted appointment instants use UTC.
- Six services and 4–5 doctors; service durations are positive multiples of 15 minutes. Selectable starts advance by 15 minutes; appointments occupy the full service duration.
- Services have Price and IsStartingPrice. An indicative price must not become a promise of a final treatment price.
- ADR-003 requires atomic Redis holds over all occupied quanta, TTL 300 seconds, and a UUID v4 holdToken. SQL Server is the final authority on booking conflicts: transactional UPDLOCK, HOLDLOCK and interval intersection checks.
- Uniqueness of (DoctorId, StartAtUtc) alone does not prevent interval overlap. Do not present it as the concurrency guarantee.
- Booking codes use ND-XXXXXX, excluding 0/O and 1/I. Status lookup and cancellation require both code and phone.
- No patient accounts, clinical records, revenue analytics, or separate Doctor/Manager workflows in MVP.

### Required design decisions

#### 1. Domain model and persistence

- Choose canonical entity names and resolve Appointments versus Bookings, and persisted ScheduleSlots versus generated availability.
- Cover services, doctors, doctor-service eligibility, working availability and exceptions, bookings, and staff users. Explain whether case studies need persistence now or can remain content outside the schema.
- Decide between booking contact snapshots and separate patient/contact entities for anonymous patients. A phone number is not a unique patient identity.
- For each table, specify columns, exact SQL Server types, lengths/precision, nullability, defaults, primary/foreign keys, unique/check constraints, indexes, and delete behavior. Include an ER diagram with cardinalities.
- Specify corresponding CLR types and the EF Core mapping approach without implementation classes. Choose UTC representation/precision, ID strategy, enum storage, and concurrency/version fields where needed.
- Separate DB constraints, transactional business validation, and API validation. Cover aligned positive duration, valid intervals, price constraints, and referential integrity.
- Define how edits/deactivation of doctors and services affect existing bookings and future availability. Specify snapshots needed to preserve historical duration and price meaning.
- Define minimum staff credential storage without plaintext passwords or seeded production secrets. Reserved roles do not imply implementing future authorization workflows.

#### 2. Calendar and availability

- Recommend a working-time model with multiple working intervals, breaks, days off, and date-specific overrides. Define override precedence and validation of overlapping schedule entries.
- Explain local dates versus UTC instants with a Novosibirsk example crossing a UTC date boundary. Use half-open intervals [start, end) to allow adjacent bookings.
- Define the 15-minute alignment origin, treatment of past starts, and full containment of an appointment in working availability. Account for service duration and doctor-service eligibility.
- Identify unspecified booking horizon, lead time, and cancellation cutoff rules. Separate proposed defaults from accepted requirements.
- State whether rooms/chairs are independent resources. The concept mentions four rooms but does not define allocation: recommend an MVP boundary and describe its limitation instead of inventing capacity rules.

#### 3. Booking lifecycle and data access

- Provide a status transition table with actors, terminal states, and exact statuses that occupy time. Do not add Completed/NoShow workflows solely because they appeared in the old task; explain any reserved values.
- Describe public creation, staff creation, confirmation, cancellation, and rescheduling. A failed move preserves the original booking. Identify all writers sharing the concurrency protocol, including changes to schedules/eligibility that could invalidate bookings.
- Specify code alphabet, uniqueness/collation behavior, and bounded collision retry; the public code is not the primary key. Define phone normalization for code-plus-phone lookup.
- Specify minimum consent evidence and creation/update metadata. List retention/deletion policy as unresolved if absent; do not invent a legal retention period.
- Define duplicate confirmation and lost-response retry behavior. Distinguish an idempotent retry from using a consumed hold for a different booking.

#### 4. Concurrency and Redis boundary

- Supply transaction-level pseudocode and representative SQL lock/read shapes for conflict detection and writing. These are design evidence, not executable migrations or endpoints.
- Justify indexes and isolation/locking behavior, including an empty conflicting range. Lock hints alone are not proof. Describe deadlock retry boundaries and consistent lock order for moves between doctors/intervals.
- Show interleavings for two different-start, overlapping requests and for staff/public writes; explain why at most one conflicting booking commits.
- Specify Redis key/value shapes, quantum alignment, token binding to doctor/service/interval, atomic acquisition, and ownership-checked release. Commit SQL before cleanup; cleanup cannot delete another token's hold.
- Address the ADR requirement to accept an expired hold when the interval is free. Explain how a genuine expired token is distinguished from an arbitrary token, and what happens if another valid hold now covers the interval. If unresolved by the ADR, document the gap and recommend an amendment for review; do not mark it accepted.
- Cover Redis failure, expiry during confirmation, SQL rollback, SQL commit followed by cleanup failure, and client retry after a lost response. Separate durable SQL guarantees from temporary holds; do not claim a distributed transaction exists.
- Specify availability inputs for Task 004, including active SQL bookings and live Redis holds. Provide a reproducible development hold-fixture strategy without implementing the hold endpoint.

#### 5. Seeds and Task 004 handoff

- Map all six services to exact seed values from the business concept, including price kind and duration. Use deterministic identifiers and repeatable seeding. Supply 4–5 fictional doctor profiles and eligible services.
- Define a fictional working-calendar fixture sufficient for Task 004. Mark fixture hours/dates as development data rather than approved clinic policy.
- Separate the minimum initial migration for Task 004 from later schema work. Do not force unrelated public content or authentication implementation into the slot slice.
- List remaining decisions needed for Task 004, including the proposed GET /api/slots query/response shape, validation, date semantics, and failure behavior. These are handoff proposals; do not rewrite Task 004 here.

### Deliverables and allowed changes

1. Create `.agent-context/general/05-database-design.md` in Russian with explicit DRAFT / awaiting architecture review status. Include assumptions, ER diagram, data dictionary, lifecycle, concurrency analysis, seeds, and Task 004 handoff.
2. Include an open-decisions table: question, recommendation, impact, and whether it blocks implementation. Distinguish accepted requirements from proposals awaiting approval.
3. Include a verification matrix with setup, actions/interleavings, and expected outcomes. Cover at least:
   - 45/60/90-minute procedures, working-hour containment, breaks, days off;
   - adjacent intervals, different-start overlaps, independent doctors;
   - empty-range races, staff/public races, failed moves, cancellation;
   - live/expired/foreign holds, safe cleanup, Redis failure, SQL rollback, duplicate confirmation;
   - UTC/local-date boundaries, invalid duration, code collisions, service edits preserving history.
4. Add a concise session entry in `.agent-context/logs/` and update progress notes in this task and roadmap.md. Keep Task 003 IN_PROGRESS until explicit architectural acceptance; Task 004 stays TODO.
5. Finish with changed files, recommendations, blockers, review checklist, and checks actually performed. Do not report planned tests as passed.

Allowed changes: the design document, progress notes in this task and roadmap, and the new log entry. Report other corrections as follow-up items. Preserve unrelated working-tree changes. Do not modify ADRs without explicit approval.

### Acceptance criteria

- The design follows current MVP scope and ADRs, and exposes source conflicts.
- Each proposed entity has an implementable data dictionary, relations, constraints, indexes, and EF mapping plan. Alternatives have a justified recommendation.
- Calendar rules, blocking statuses, snapshots, and booking writers form one coherent model.
- Concurrency reasoning includes transaction/index details and concrete interleavings, including empty ranges. Redis failure/expiry behavior and ADR gaps are explicit.
- Seed fixtures and handoff allow Task 004 to be scoped without inventing core domain rules.
- Verification scenarios are reviewable; product/architecture blockers are separated from routine implementation choices.
- No application implementation or unapproved ADR change is included. Check naming, repository links, and task/roadmap status consistency.
- Delivery of a draft does not complete Task 003: explicit architecture review and user acceptance are required.
