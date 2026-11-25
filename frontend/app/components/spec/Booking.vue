<!-- Показывает валидацию формы без создания реальной записи. -->
<script setup lang="ts">
import { useRegleSchema } from '@regle/schemas'
import { z } from 'zod'

const services = ['3D-диагностика', 'Консультация ортопеда']
const schema = z.object({
  name: z.string().trim().min(2, 'Введите имя, минимум два символа.'),
  service: z.string().min(1, 'Выберите услугу.')
})
const form = ref({ name: '', service: '3D-диагностика' })
const { r$ } = useRegleSchema(form, schema, { autoDirty: false })
const confirmed = ref(false)
// Открывает уведомление только после проверки всей формы.
async function submit() {
  const result = await r$.$validate()
  confirmed.value = result.valid
}
</script>

<template>
  <form class="surface-box grid gap-4" novalidate @submit.prevent="submit">
    <NSelect v-model="form.service" label="Услуга" :options="services" />
    <NInput v-model="form.name" label="Имя пациента" required minlength="2" autocomplete="given-name"
      :error="r$.name.$errors[0]" @blur="r$.name.$touch()" />
    <NInput label="Филиал" model-value="Новосибирск, Красный проспект, 42" disabled />
    <NButton type="submit" class="justify-self-start">Проверить форму</NButton>
    <NToast v-model:open="confirmed" title="Форма заполнена верно" />
  </form>
</template>
