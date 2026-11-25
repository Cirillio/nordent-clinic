<!-- Сохраняет общую иерархию действий в формах и навигации. -->
<script setup lang="ts">
withDefaults(defineProps<{ variant?: 'primary' | 'secondary' | 'ghost' | 'danger' }>(), { variant: 'primary' })
</script>

<template>
  <button type="button" class="btn" :class="`btn-${variant}`"><slot /></button>
</template>
