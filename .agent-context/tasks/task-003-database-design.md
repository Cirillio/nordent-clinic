# Task 003 — Проектирование базы данных (MS SQL + EF Core)

- **Статус:** `TODO`
- **Исполнитель:** User + AI Agent
- **Зависимости:** `task-002-mvp-scope.md`
- **Контекст:** `.agent-context/general/01-business-concept.md`, `.agent-context/general/03-architecture-decisions.md`

## Цель
Совместно спроектировать реляционную схему базы данных в **MS SQL Server** и модель сущностей для **Entity Framework Core**.

## Что нужно продумать
1. Основные таблицы и связи: `Services`, `Doctors`, `DoctorServices`, `ScheduleSlots`, `Appointments`, `CaseStudies` (и `Patients` / контакты).
2. Гарантии целостности на уровне БД: уникальный индекс на занятый слот (`DoctorId + StartTime` или `SlotId`), защита от двойного бронирования в связке с Redis.
3. Хранение цен (в рублях `decimal(18,2)` / `int`), статусов записей (`Pending`, `Confirmed`, `Cancelled`, `Completed`), временных зон (UTC в БД, Новосибирск `UTC+7` на отображении).
4. План seed-данных (6 услуг и 4–5 врачей NORDENT).

## Результат
Утверждённая ER-схема / описание сущностей и переход к созданию `AppDbContext` и первой миграции EF Core.
