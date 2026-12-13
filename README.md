# NORDENT

Веб-платформа и система онлайн-записи для бутиковой стоматологической клиники (Новосибирск).  
Проект построен как full-stack монорепозиторий с акцентом на честный пользовательский сценарий бронирования, строгую типизацию контрактов и сдержанную редакционную дизайн-систему.

---

## Что работает

В Nuxt доступна витрина компонентов `/design-system`. API отдаёт каталог услуг и врачей для выбранной услуги через `GET /api/services`, `GET /api/services/{id}` и `GET /api/doctors?serviceId=<guid>`. Для врачей нужны миграция AddDoctors и заполненные связи с услугами.

В плане MVP пациент выбирает время с шагом 15 минут. После оформления запись занимает врача и кабинет и ждёт подтверждения администратора. Расчёт окон, удержание в Redis и создание записи ещё в разработке.

Для первого экрана лендинга запланирован Orchard Core. Редактор сможет менять текст и фото без деплоя. Nuxt отвечает за вёрстку, Nordent.Api — за цены, длительности и запись. [Задача интеграции](.agent-context/tasks/task-009-orchard-landing.md)

## Технологический стек

| Слой | Технологии |
|---|---|
| **Frontend** | Nuxt, Vue 3.5+, TypeScript, Tailwind CSS, Reka UI, Regle + Zod, Phosphor Icons |
| **Backend** | C#, ASP.NET Core, Entity Framework Core |
| **База данных и кэш** | MS SQL Server, Redis (удержание слотов в плане MVP) |
| **Контент (план)** | Orchard Core, headless CMS |
| **Инфраструктура** | Docker, Docker Compose, Makefile, GitHub Actions CI/CD |

---

## Структура репозитория

```text
nordent-clinic/
├── frontend/             # Nuxt-приложение (в разработке, Этап 3)
├── backend/              # ASP.NET Core API + EF Core (в разработке, Этап 2)
├── .github/workflows/    # CI/CD пайплайны с фильтрацией по paths (Этап 1)
├── .agent-context/       # Документация, ADR, исследование рынка, задачи и UI-кит
│   ├── general/          # Бизнес-концепция, аналитика клиник, ADR и nordent-design-system.html
│   ├── rules/            # Правила дизайна, фронтенда, бэкенда и Git
│   ├── tasks/            # Дорожная карта и бэклог
│   └── logs/             # Журнал сессий и принятых решений
├── AGENTS.md             # Входная точка контекста для ИИ-агентов
└── README.md
```

---

## Локальная проверка каталога

Из корня репозитория при настроенном Docker Compose, Node.js и .NET 9 выполните команды ниже. Дождитесь готовности SQL Server. Проверка применяет миграции в одноразовой БД и удаляет её после запуска. [Требования и диагностика](backend/tests/README.md)

```bash
docker compose up -d --wait mssql
dotnet tool restore
node backend/tests/integration.mjs
```

Для сборки API есть `make build-api`. Состояние основной БД и ограничения проверок описаны в [сводке](.agent-context/general/06-current-state.md).

*Требование для локального запуска: официальный образ MS SQL Server в Docker требует от 2 ГБ оперативной памяти.*

---

## Документация и дизайн-система

- [Бизнес-концепция клиники](./.agent-context/general/01-business-concept.md)
- [Анализ рынка Новосибирска и референсы](./.agent-context/general/02-market-and-design-research.md)
- [Архитектурные решения (ADR)](./.agent-context/general/03-architecture-decisions.md)
- [Дорожная карта (Roadmap)](./.agent-context/tasks/roadmap.md)
- [Витрина дизайн-системы (HTML UI Kit)](./.agent-context/general/ui-kit/nordent-design-system.html)
- [Бренд, арт-дирекшен и тексты](.agent-context/general/ui-kit/README.md)
