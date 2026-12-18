# 2026-12-18 · Единый менеджер пакетов Bun для frontend

- Решение пользователя: использовать `bun` и существующий `frontend/bun.lock`.
- Удалён локально созданный неотслеживаемый `frontend/package-lock.json`; зависимости переустановлены начисто через `bun install --frozen-lockfile --ignore-scripts`.
- Обнаружена особенность Bun 1.4.5: `bun run` для `postinstall` (`nuxt prepare`) и `typecheck` (`nuxt typecheck`) не находит `@nuxt/kit` и `vue-tsc`, тогда как `bun x nuxt prepare` и `bun x nuxt typecheck` с Node 22 завершаются успешно (код 0).
- Обновлены `.github/workflows/ci.yml` (`oven-sh/setup-bun@v2` + `actions/setup-node@v4`, `bun install --frozen-lockfile --ignore-scripts`, `bun x nuxt prepare`, `bun x nuxt typecheck`), `Makefile` (`lint-web`) и `frontend/Dockerfile` (копирование бинарника из `oven/bun:1-alpine` в `node:22-alpine`).
- Фактическая проверка: локально прошли чистая установка (503 пакета), `bun x nuxt prepare` и `bun x nuxt typecheck`. Сборка Docker-образа и запуск GitHub Actions CI не выполнялись.
