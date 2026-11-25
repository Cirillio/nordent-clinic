<!-- Объясняет состояние и оставляет место для следующего действия. -->
<script setup lang="ts">
defineProps<{ title: string; description: string }>()
</script>

<template>
  <div class="state-box">
    <span class="state-code">Нет результатов</span>
    <h3 class="t-h3">{{ title }}</h3><p class="text-muted">{{ description }}</p><slot />
  </div>
</template>
