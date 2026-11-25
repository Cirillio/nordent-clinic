<!-- Передаёт порядок этапов лечения. -->
<script setup lang="ts">
defineProps<{ items: { title: string; text: string }[] }>()
</script>

<template>
  <ol class="timeline"><li v-for="item in items" :key="item.title" class="tl-item">
    <strong>{{ item.title }}</strong><p class="text-muted">{{ item.text }}</p>
  </li></ol>
</template>
