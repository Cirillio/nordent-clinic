# Task 001 — Реализация дизайн-системы и UI-кита на фронтенде

- **Статус:** `DONE`
- **Исполнитель:** Frontend / AI Agent
- **Контекст:** `.agent-context/rules/design-and-ui.md`, `.agent-context/rules/code-and-architecture.md`, `.agent-context/general/ui-kit/nordent-design-system.html`

## Цель
Перенести эталонную дизайн-систему **NORDENT** из HTML UI-кита в Nuxt-приложение (`frontend/`) с использованием `Tailwind CSS`, `Reka UI`, `@phosphor-icons/vue` и строгого TypeScript.

## Требования
1. **Токены и базовые стили (`frontend/app/assets/css/`):**
   - Цветовая система (`Stone #F6F4F0` / `Obsidian #111110` / `Deep Pine #1D3534`), `light-dark()` и переключатель `Light / Dark / System`.
   - Типографика (`Cormorant Garamond` + `Onest`, `tabular-nums`), hairline-границы `1px`, скругления `2px`, без `box-shadow` в состоянии покоя.
2. **Атомарные и доменные компоненты (`frontend/app/components/n/`):**
   - Префикс `N` (`<NButton />`, `<NInput />` с плавающим лейблом на верхнем бордере, `<NSelect />`, `<NTag />`, `<NTabs />`, `<NBreadcrumbs />`, `<NPopover />`, `<NDialog />`, `<NDrawer />`, `<NToast />`, `<NAccordion />`, `<NAvatar />`, `<NSkeleton />`, `<NNotice />`, `<NEmptyState />`, `<NErrorState />`, `<NCalendar />`, `<NBeforeAfter />`, `<NTimeline />`, `<NCarousel />`, `<NTable />`, `<NDropzone />`).
   - Интерактивные примитивы строить поверх **Reka UI**.
   - Строгий TypeScript без `any`.
3. **Страница-витрина:**
   - В `frontend/app/pages/` собрать страницу, демонстрирующую все готовые компоненты и их состояния (Light/Dark, ошибки, скелетоны, empty, поповеры, модалки, карусель, плеер), аналогичную `nordent-design-system.html`.

## Критерии приёмки (Definition of Done)
- Все компоненты лежат в `frontend/app/components/n/` и используются на странице-витрине.
- Проходят `npm run typecheck` и `npm run build` в `frontend/`.
- Визуально и по a11y соответствует `.agent-context/rules/design-and-ui.md`.
