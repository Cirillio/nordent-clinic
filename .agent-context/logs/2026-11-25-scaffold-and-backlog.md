# 2026-11-25 — Базовый каркас монорепо и обновление стека

## Что сделано
1. Развёрнут технический каркас монорепо в `/home/cirillio/web/nordent-clinic/` без доменных сущностей:
   - Инфраструктура: `docker-compose.yml` (MS SQL 2022, Redis 7, backend, frontend), `Makefile`, `.env.example`, `.gitignore`, `.github/workflows/ci.yml`.
   - Backend: `Nordent.Api` (`net9.0`), OpenAPI, CORS, `/health`, `/api/ping`, `StackExchange.Redis`, `Dockerfile`.
   - Frontend: Nuxt `4.7.0`, Vue `3.5.46`, Tailwind `4.3.5`, Reka UI `2.11.0`, Regle `1.30.1`, Zod `4.6.7`, Phosphor Icons `2.2.1`, TypeScript `7.0.2`.
2. Выполнена проверка `docker compose config` и `dotnet build` (0 ошибок, 0 предупреждений).
3. Актуализирован `tasks/roadmap.md`: заведены 3 приоритетные задачи (реализация дизайн-системы на Nuxt в `components/n/`, границы MVP, проектирование БД).
