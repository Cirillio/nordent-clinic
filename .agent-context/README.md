# .agent-context — память и контекст проекта NORDENT

Централизованное хранилище знаний, правил, задач и логов работы над проектом.

## Структура

```text
.agent-context/
├── general/                       # Концепция, исследования, ADR и эталонный UI-кит
│   ├── 01-business-concept.md
│   ├── 02-market-and-design-research.md
│   ├── 03-architecture-decisions.md
│   └── ui-kit/nordent-design-system.html
├── rules/                         # Обязательные правила разработки и дизайна
│   ├── design-and-ui.md
│   └── code-and-architecture.md
├── tasks/                         # Дорожная карта и бэклог задач
│   └── roadmap.md
├── logs/                          # Журнал сессий и ключевых изменений
│   └── 2026-11-25-discovery-and-uikit.md
└── README.md
```

## Порядок работы для агента
1. Перед стартом задачи прочитать `rules/` и актуальный статус в `tasks/roadmap.md`.
2. При необходимости сверить домен и ADR — смотреть `general/`.
3. По итогам работы обновить статус в `tasks/roadmap.md` и добавить запись в `logs/`.
