<!-- Проверяет локальный файл одинаково при выборе и перетаскивании. -->
<script setup lang="ts">
import { PhUploadSimple } from '@phosphor-icons/vue'
const file = defineModel<File>()
const error = ref('')
// Показывает результат проверки до передачи файла потребителю.
function select(candidate?: File) {
  if (!candidate) return
  error.value = !/\.(dcm|pdf|jpe?g)$/i.test(candidate.name) ? 'Выберите DICOM, PDF или JPG.' :
    candidate.size > 50_000_000 ? 'Файл превышает 50 МБ.' : ''
  file.value = error.value ? undefined : candidate
}
// Сбрасывает нативный выбор для повторной проверки того же файла.
function change(event: Event) {
  if (!(event.target instanceof HTMLInputElement)) return
  select(event.target.files?.[0])
  event.target.value = ''
}
</script>

<template>
  <label class="dropzone" @dragover.prevent @drop.prevent="select($event.dataTransfer?.files[0])">
    <PhUploadSimple :size="24" /><strong>Перетащите снимок или выберите файл</strong>
    <span class="text-muted">DICOM, PDF, JPG до 50 МБ</span>
    <input class="sr-only" type="file" accept=".dcm,.pdf,.jpg,.jpeg" @change="change">
    <span role="status">{{ error || file?.name }}</span>
  </label>
</template>
