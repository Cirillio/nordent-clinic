<!-- Объясняет состояние и оставляет место для следующего действия. -->
<script setup lang="ts">
defineProps<{ title: string; code: number; description: string }>()
</script>

<template>
  <div class="state-box state-box--error">
    <span class="state-code">{{ code }}</span>
    <h3 class="t-h3">{{ title }}</h3><p class="text-muted">{{ description }}</p><slot />
  </div>
</template>
