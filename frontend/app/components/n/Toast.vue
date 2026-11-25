<!-- Озвучивает результат действия без перемещения фокуса. -->
<script setup lang="ts">
import { ToastProvider, ToastRoot, ToastTitle, ToastClose, ToastViewport } from 'reka-ui'
const open = defineModel<boolean>('open', { default: false })
defineProps<{ title: string }>()
</script>

<template>
  <ToastProvider label="Уведомление">
    <ToastRoot v-model:open="open" class="notice kit-menu">
      <ToastTitle>{{ title }}</ToastTitle><ToastClose aria-label="Закрыть уведомление">×</ToastClose>
    </ToastRoot>
    <ToastViewport class="kit-toasts" label="Уведомления (F8)" />
  </ToastProvider>
</template>
