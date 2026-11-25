<!-- Показывает путь к текущему разделу. -->
<script setup lang="ts">
defineProps<{ items: { label: string; href?: string }[] }>()
</script>

<template>
  <nav aria-label="Хлебные крошки"><ol class="breadcrumbs">
    <li v-for="item in items" :key="item.label">
      <a v-if="item.href" :href="item.href">{{ item.label }}</a><span v-else aria-current="page">{{ item.label }}</span>
    </li>
  </ol></nav>
</template>
