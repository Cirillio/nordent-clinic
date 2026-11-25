<script setup lang="ts">
const config = useRuntimeConfig();
</script>

<template>
  <main class="min-h-screen px-6 py-12 max-w-4xl mx-auto">
    <header class="pb-6 border-b border-[var(--line)] flex items-baseline justify-between">
      <span class="text-sm font-semibold tracking-[0.22em] uppercase">NORDENT</span>
      <span class="text-xs text-[var(--text-secondary)]">API: {{ config.public.apiBase }}</span>
    </header>
    <section class="py-12">
      <h1 class="text-3xl font-medium tracking-tight mb-3">Каркас приложения готов</h1>
      <p class="text-sm text-[var(--text-secondary)]">
        Nuxt + Tailwind + Reka UI + Regle + Zod + Phosphor. Следующий шаг — доменная модель и схема БД.
      </p>
    </section>
  </main>
</template>
