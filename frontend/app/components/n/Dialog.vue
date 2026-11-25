<!-- Даёт доступ к дополнительным сведениям с возвратом фокуса к кнопке. -->
<script setup lang="ts">
import { DialogRoot, DialogTrigger, DialogPortal, DialogContent, DialogTitle, DialogDescription, DialogOverlay, DialogClose } from 'reka-ui'
defineProps<{ trigger: string; title: string; description: string }>()
</script>

<template>
  <DialogRoot>
    <DialogTrigger as-child><NButton variant="secondary">{{ trigger }}</NButton></DialogTrigger>
    <DialogPortal><DialogOverlay class="kit-backdrop" />
      <DialogContent class="kit-panel center">
        <DialogTitle class="t-h2">{{ title }}</DialogTitle>
        <DialogDescription class="text-muted">{{ description }}</DialogDescription>
        <slot />
        <DialogClose as-child><NButton variant="secondary">Закрыть</NButton></DialogClose>
      </DialogContent>
    </DialogPortal>
  </DialogRoot>
</template>
