import { z } from 'zod'
import { createError } from '#app'

const duration = z.int().positive().multipleOf(15)

// Начальные GUID клиники допускают произвольные биты версии.
export const serviceSchema = z.object({
  id: z.guid(),
  name: z.string(),
  price: z.number().nonnegative(),
  isStartingPrice: z.boolean(),
  durationMinutes: duration,
})

export const doctorSchema = z.object({
  id: z.guid(),
  fullName: z.string(),
  specialty: z.string(),
  durationMinutes: duration,
})

export const roomSchema = z.object({ id: z.guid(), name: z.string() })

export const slotQuerySchema = z.object({
  serviceId: z.guid(),
  date: z.iso.date(),
  doctorId: z.guid().optional(),
})

const utcInstant = z.iso.datetime({ offset: true }).regex(/(Z|\+00:00)$/)

export const slotsSchema = slotQuerySchema.pick({ serviceId: true, date: true }).extend({
  timeZone: z.literal('Asia/Novosibirsk'),
  slots: z.array(z.object({
    doctorId: z.guid(),
    doctorFullName: z.string(),
    roomId: z.guid(),
    roomName: z.string(),
    startLocalTime: z.iso.time(),
    endLocalTime: z.iso.time(),
    startAtUtc: utcInstant,
    endAtUtc: utcInstant,
    durationMinutes: duration,
  })),
})

export type SlotQuery = z.infer<typeof slotQuerySchema>
export type Slot = z.infer<typeof slotsSchema>['slots'][number]

// Время уже рассчитано в клинике, поэтому часовой пояс устройства не участвует.
export function formatClinicTime(time: Slot['startLocalTime']) {
  return time.slice(0, 5)
}

const problemSchema = z.object({
  title: z.string().optional(),
  detail: z.string().optional(),
  errors: z.record(z.string(), z.array(z.string())).optional(),
})

// Пропускает в состояние страницы только проверенные данные API и поля ProblemDetails.
export async function readCatalog<T>(baseURL: string, path: string, schema: z.ZodType<T>, signal: AbortSignal) {
  let response
  try {
    response = await $fetch.raw<unknown>(path, { baseURL, signal, retry: 0, ignoreResponseError: true })
  } catch (error) {
    if (signal.aborted) throw error
    throw createError({ statusCode: 503, message: 'Сервис временно недоступен.' })
  }

  if (!response.ok) {
    const problem = problemSchema.safeParse(response._data)
    throw createError({
      statusCode: response.status,
      message: problem.data?.title || 'Не удалось загрузить данные.',
      data: problem.data,
    })
  }

  const result = schema.safeParse(response._data)
  if (!result.success) {
    throw createError({ statusCode: 502, message: 'Сервис вернул данные в неожиданном формате.' })
  }
  return result.data
}
