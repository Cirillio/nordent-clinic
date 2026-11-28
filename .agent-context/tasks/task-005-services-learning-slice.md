# Task 005 · Учебный backend-срез каталога услуг

- **Статус:** DONE · 29 ноября 2026.
- **Цель:** восстановить C#/ASP.NET Core, изучить EF Core, SQL-схему, миграции и HTTP на небольшом рабочем сценарии.
- **Границы:** каталог услуг без авторизации, управления, врачей, расписания и Redis hold. Завершение не означает приёмку Task 003 или Task 004.

## Результат

- Service, AppDbContext, ServiceConfiguration и ограничения SQL.
- Миграции CreateServices и SeedServices; шесть услуг по бизнес-концепции, постоянные Guid, повторный database update без дублей.
- SQL-скрипты backend/sql/: создание таблицы, эксперимент CHECK/ROLLBACK, начальные данные.
- Контракты ServiceResponse, сервис ServiceCatalogService и ServicesController с GET /api/services и GET /api/services/{id}.
- Контроллеры через AddControllers/MapControllers; сервис и контекст scoped; EF используется напрямую из сервиса. Отдельного слоя repositories нет.
- HTTP-контракт: список 200/[], одна услуга 200/404, некорректный Guid 400, SQL-ошибка 503 без деталей исключения.

## Изучено вместе с пользователем

Сущность и DTO; class/record; Guid, required, set/init; primary constructor и передача DbContextOptions базовому классу; DbSet и Set<T>(); конфигурация модели; миграции Up/Down и snapshot; SQL-типы, PK/CHECK, INSERT и ROLLBACK; история миграций; Docker volume и пароль SQL; seed; DI/scoped; Minimal APIs и контроллеры; HTTP-запрос/ответ, JSON, model binding, CancellationToken, nullable результат.

## Проверки и ограничения

Сборка backend и реальные HTTP/SQL-проверки прошли; сценарии описаны в [актуальной сводке](../general/06-current-state.md). Основной каталог не повреждён. Временные тестовые БД и процессы удалены/остановлены. Постоянный автоматизированный набор HTTP-тестов ещё не добавлен. Runtime .NET 9 на этой машине отсутствует; использовался временный roll-forward. Срез не проверяет весь Docker-стенд или CI.

## Дальше

Закрепить LINQ/SQL и обработку запросов, затем согласовать минимальный срез врачей/расписания. Двигаться по учебному режиму: объяснение нового понятия, небольшой шаг, проверка и чтение кода. Не начинать автоматически CRUD или конкурентное бронирование.
