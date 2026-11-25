# 03. Архитектурные решения (ADR)

## ADR-001: Структура репозитория — Monorepo

- **Решение:** единый репозиторий `nordent-clinic` с подпапками `frontend/`, `backend/`, `.github/workflows/`, `docker-compose.yml`, `Makefile`, `.agent-context/`.
- **Причина:** один разработчик, единый `docker-compose` для локального запуска, синхронные правки DTO (C#) и Zod-схем (Nuxt) в одном коммите, простая настройка CI/CD по `paths`.

## ADR-002: Технологический стек

- **Frontend (`frontend/`):** Nuxt (Vue 3.5+), TypeScript, Tailwind CSS, Reka UI, Regle + Zod, Phosphor Icons.
- **Backend (`backend/`):** C#, ASP.NET Core, Entity Framework Core, MS SQL Server.
- **Кэш / блокировки / фоновые задачи:** Redis (вместо Celery).
- **Инфраструктура:** Docker / Docker Compose, Makefile, GitHub Actions CI/CD.

## ADR-003: Redis вместо Celery

- **Решение:** использовать **Redis** (+ .NET `BackgroundService` / `Hangfire` при необходимости отложенных задач), отказаться от Celery.
- **Причина:** Celery — Python-фреймворк; тащить второй рантайм к ASP.NET Core нецелесообразно. Redis закрывает реальные задачи домена на одном бэкенде:
  - Distributed Lock на временной слот (5 минут на время оформления записи, защита от двойного бронирования).
  - Кэширование прайса, услуг и расписания врачей.
  - Pub/Sub или фоновая очередь для уведомлений и очистки просроченных броней.

## ADR-004: Ограничения локального/VPS окружения (MS SQL)

- **Контекст:** официальный образ `mcr.microsoft.com/mssql/server` требует от ~2 ГБ RAM.
- **Решение:** учитывать лимиты памяти в `docker-compose.yml` и задокументировать минимальные требования для деплоя на VPS.

## ADR-005: Единая дизайн-система и паттерны доступности

- **Решение:** использовать токены и компонентные правила из `.agent-context/ui-kit/nordent-design-system.html`:
  - Нативные `dialog` / `popover` (или Reka UI с корректным focus trap и Escape).
  - Валидация после взаимодействия (`:user-invalid` / Regle на `blur`/`submit`), плавающие лейблы.
  - Обязательные состояния `Skeleton`, `Error` (409 конфликт слота, 503 сеть) и `Empty` (пустой поиск, нет окон на дату, пустой ЛК).
