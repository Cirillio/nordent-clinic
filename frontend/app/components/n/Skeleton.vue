<!-- Сообщает о загрузке, скрывая декоративные линии от скринридера. -->
<script setup lang="ts">
defineProps<{ label: string }>()
</script>

<template>
  <div role="status" class="space-y-3"><span class="sr-only">{{ label }}</span>
    <div class="skel h-5 w-2/3" /><div class="skel h-3 w-full" /><div class="skel h-3 w-4/5" />
  </div>
</template>
