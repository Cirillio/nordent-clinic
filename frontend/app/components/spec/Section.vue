<!-- Сохраняет иерархию заголовков и ссылок на разделы витрины. -->
<script setup lang="ts">
defineProps<{ id: string; title: string; index: string; description: string }>()
</script>

<template>
  <section class="spec-row" :aria-labelledby="id">
    <header class="spec-index"><span class="spec-num">{{ index }}</span>
      <h2 :id="id" class="spec-name">{{ title }}</h2><p class="spec-desc">{{ description }}</p>
    </header>
    <div class="spec-content"><slot /></div>
  </section>
</template>
