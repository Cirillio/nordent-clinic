<!-- Выделяет контекстное сообщение внутри раздела. -->
<script setup lang="ts">
defineProps<{ label: string }>()
</script>

<template>
  <div class="notice"><slot /><strong class="notice-tag">{{ label }}</strong></div>
</template>
