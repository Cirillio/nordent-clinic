import type { MaybeRefOrGetter } from 'vue'
import { z } from 'zod'
import {
  doctorSchema, readCatalog, roomSchema, serviceSchema, slotsSchema, slotQuerySchema,
  type SlotQuery,
} from '~/services/catalog'

// Изолирует состояние экземпляра и сразу убирает данные от прежнего выбора.
function useCatalogRequest<T>(resource: string, path: () => string | null, schema: z.ZodType<T>, isEmpty: (data: T) => boolean) {
  const config = useRuntimeConfig()
  const base = import.meta.server && config.apiBase ? config.apiBase : config.public.apiBase
  const url = computed(path)
  const waiting = ref(false)
  const request = useAsyncData(`catalog:${resource}:${useId()}`, (_, { signal }) => {
    if (!url.value) throw createError({ statusCode: 400, message: 'Проверьте параметры запроса.' })
    return readCatalog(base, url.value, schema, signal)
  }, { immediate: Boolean(url.value), enabled: () => Boolean(url.value), dedupe: 'cancel' })

  watch(url, (next, _, cleanup) => {
    request.clear()
    waiting.value = Boolean(next)
    if (!next) return
    const timer = setTimeout(() => {
      waiting.value = false
      void request.execute()
    }, 150)
    cleanup(() => clearTimeout(timer))
  }, { flush: 'sync' })

  const status = computed(() => {
    if (waiting.value) return 'pending'
    const data = request.data.value
    if (request.status.value === 'success' && data !== undefined && isEmpty(data)) return 'empty'
    return request.status.value
  })
  return { data: request.data, error: request.error, status, refresh: request.refresh }
}

// Предоставляет публичный прайс для главной страницы и записи.
export function useServices() {
  return useCatalogRequest('services', () => '/api/services', serviceSchema.array(), items => !items.length)
}

// Загружает выбранную услугу по прямой ссылке.
export function useService(id: MaybeRefOrGetter<string | null>) {
  return useCatalogRequest('service', () => {
    const guid = z.guid().safeParse(toValue(id))
    return guid.success ? `/api/services/${guid.data}` : null
  }, serviceSchema, () => false)
}

// Ограничивает выбор врачами, оказывающими выбранную услугу.
export function useDoctors(serviceId: MaybeRefOrGetter<string | null>) {
  return useCatalogRequest('doctors', () => {
    const guid = z.guid().safeParse(toValue(serviceId))
    return guid.success ? `/api/doctors?serviceId=${guid.data}` : null
  }, doctorSchema.array(), items => !items.length)
}

// Даёт администратору список активных кабинетов.
export function useRooms() {
  return useCatalogRequest('rooms', () => '/api/rooms', roomSchema.array(), items => !items.length)
}

// Поддерживает выбор одного врача и просмотр всех вариантов на местную дату.
export function useClinicSlots(filters: MaybeRefOrGetter<SlotQuery | null>) {
  return useCatalogRequest('slots', () => {
    const query = slotQuerySchema.safeParse(toValue(filters))
    if (!query.success) return null
    const { serviceId, date, doctorId } = query.data
    const params = new URLSearchParams({ serviceId, date })
    if (doctorId) params.set('doctorId', doctorId)
    return `/api/slots?${params}`
  }, slotsSchema, data => !data.slots.length)
}
