<!-- Показывает стоимость и длительность услуг в сравнимых колонках. -->
<script setup lang="ts">
defineProps<{ caption: string; rows: { name: string; duration: string; price: string }[] }>()
</script>

<template>
  <div class="table-wrap"><table class="nd-table"><caption class="sub-label">{{ caption }}</caption>
    <thead><tr><th scope="col">Услуга</th><th scope="col">Длительность</th><th scope="col">Стоимость</th></tr></thead>
    <tbody><tr v-for="row in rows" :key="row.name"><th scope="row">{{ row.name }}</th><td>{{ row.duration }}</td><td class="num">{{ row.price }}</td></tr></tbody>
  </table></div>
</template>
