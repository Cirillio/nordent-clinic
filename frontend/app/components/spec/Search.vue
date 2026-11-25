<!-- Показывает локальную фильтрацию каталога и пустой результат. -->
<script setup lang="ts">
const query = ref('')
const items = ['3D-диагностика + КТ', 'Ковалёв А.С. / Ортопед', 'Виниры E-max']
const results = computed(() => items.filter(item => item.toLocaleLowerCase('ru').includes(query.value.toLocaleLowerCase('ru'))))
</script>

<template>
  <div class="surface-box">
    <div class="sub-label">Живой поиск и состояния полей</div>
    <NInput v-model="query" label="Поиск врача или услуги" type="search" />
    <div class="suggest-list" aria-live="polite">
      <button v-for="item in results" :key="item" type="button" class="suggest-btn" @click="query = item">{{ item }}</button>
      <NEmptyState v-if="!results.length" title="Ничего не найдено" description="Попробуйте другой запрос."><NButton variant="secondary" @click="query = ''">Сбросить поиск</NButton></NEmptyState>
    </div>
    <NInput label="Филиал (фиксировано)" model-value="Новосибирск, Красный проспект, 42" disabled />
  </div>
</template>
