# NORDENT

Онлайн-запись в стоматологическую клинику в Новосибирске. Пациент выбирает услугу и время, администратор управляет расписанием и подтверждает визит.

## Что можно попробовать

- Посмотреть компоненты Nuxt и обе темы на `/design-system`. Главная пока показывает техническую заглушку.
- Получить услуги, врачей и кабинеты через API. После применения семи миграций в новой БД есть шесть услуг, пять врачей и четыре кабинета.
- Запросить начала приёмов через `GET /api/slots?serviceId=<guid>&date=2026-12-21`. Параметр `doctorId` позволяет выбрать врача. Расчёт учитывает график, исключения и длительность услуги у врача. Учёт занятых интервалов и оформление записи ещё впереди.
- В Development проверить управление графиком с временным доступом Staff. [Запуск и доступ](backend/tests/README.md)

[Состояние проекта](.agent-context/general/06-current-state.md) · [План MVP](.agent-context/tasks/roadmap.md) · [Сценарии пациента и администратора](.agent-context/general/04-product-spec.md)

## Репозиторий

| Каталог | Содержимое |
|---|---|
| `backend/Nordent.Api` | ASP.NET Core 9, EF Core, SQL Server. Redis запланирован для удержания времени |
| `backend/tests` | Интеграционный прогон через HTTP и SQL |
| `frontend` | Nuxt 4, TypeScript, Tailwind, Reka UI, Regle и Zod. Зависимости устанавливает Bun |
| `.github/workflows` | Сборка API и проверка типов Nuxt |
| `.agent-context` | [Карта документов](.agent-context/README.md), задачи и журнал решений |

## Локальный стенд

Нужны Docker Compose, .NET SDK 9 и память для всех четырёх сервисов. На контейнер SQL Server выделено до 3 ГиБ, из них процессу SQL задан лимит 2048 МБ. Остаток нужен для накладных расходов контейнера.

Для первого запуска скопируйте `.env.example` в `.env` и задайте собственный сложный `MSSQL_SA_PASSWORD`. Подойдёт длинный случайный пароль из букв, цифр и символов `-_`. Если том уже есть, используйте действующий пароль sa. Замена переменной в файле не меняет пароль в существующей БД.

Для новой локальной БД экспортируйте в текущую оболочку тот же `MSSQL_SA_PASSWORD` и, при изменении порта, `MSSQL_PORT`. Compose читает `.env` автоматически, EF CLI получает подключение из окружения. Для существующей БД предварительно сверьте [историю миграций](.agent-context/general/05-database-design.md).

```bash
docker compose up -d --wait mssql redis
dotnet tool restore
ConnectionStrings__DefaultConnection="Server=127.0.0.1,${MSSQL_PORT:-1433};Database=NordentDb;User Id=sa;Password=${MSSQL_SA_PASSWORD:?};TrustServerCertificate=True;" \
  dotnet tool run dotnet-ef database update --project backend/Nordent.Api
make up
curl --retry 10 --retry-connrefused --retry-delay 2 -fsS http://localhost:5050/health
```

По умолчанию Nuxt открывается на `http://localhost:3000`, API — на `http://localhost:5050`. В сети Compose сервер Nuxt обращается к `http://backend:8080`. При изменении портов в `.env` подставьте их в команды проверки.

`/api/ping` проверяет процесс. `/health` возвращает 200 Healthy, когда проходят SQL-запрос к базе приложения и Redis PING, или 503 Unhealthy при недоступности зависимости. Состояние схемы проверяйте отдельно через EF. Для остановки с сохранением данных используйте `make down`.

## Локальная проверка каталога и расписания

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
