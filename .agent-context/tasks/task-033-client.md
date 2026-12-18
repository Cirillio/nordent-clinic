# 033 · Контракты и состояния загрузки

[План MVP и статус](roadmap.md) · Входные задачи [010](task-010-doctor-schedule-and-slots.md)

## Результат

Описать ответы каталога и слотов в Zod. Подключить API через runtimeConfig, отмену устаревших запросов, обработку ProblemDetails и отображение времени клиники.

## Приёмка

Быстрая смена врача сохраняет последний выбор. Проверить пустой ответ, 503, неверную схему и браузер в другом часовом поясе.

[Правила интерфейса](../rules/design-and-ui.md) · [Материалы бренда](../general/ui-kit/README.md)

## Использование

[Клиент Nuxt](../../frontend/app/composables/useCatalog.ts) предоставляет `useServices()`, `useService(id)`, `useRooms()`, `useDoctors(serviceId)`, `useClinicSlots(filters)`. Для фильтров передавайте ref или геттер. Пример для страницы записи:

```ts
const { data, status, error, refresh } = useClinicSlots(() => {
  if (!serviceId.value || !date.value) return null
  return { serviceId: serviceId.value, date: date.value, doctorId: doctorId.value ?? undefined }
})
```

Дата — строка YYYY-MM-DD по Новосибирску. Для всех врачей пропустите doctorId. Для подписи времени используйте `formatClinicTime(slot.startLocalTime)` из [модуля контрактов](../../frontend/app/services/catalog.ts).

- `idle` — фильтры ещё не заполнены или некорректны.
- `pending` — ожидание после смены фильтра и загрузка. Прежние данные очищаются сразу.
- `success` и `empty` — получен проверенный ответ. Для пустого списка доступна исходная структура ответа.
- `error` — код в `error.value?.statusCode`, поля ProblemDetails в `error.value?.data`. Для повтора вызовите `refresh()`.

Для браузера настройте `NUXT_PUBLIC_API_BASE`. Сервер Nuxt использует `NUXT_API_BASE`, если он задан, иначе публичный адрес. В сети Compose внутренний адрес API — `http://backend:8080`.
