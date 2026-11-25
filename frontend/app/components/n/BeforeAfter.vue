<!-- Позволяет сравнивать две поверхности мышью и клавиатурой. -->
<script setup lang="ts">
const position = ref(50)
</script>

<template>
  <div class="ba-wrap" :style="{ '--ba-pos': position + '%' }">
    <div class="ba-layer ba-before"><slot name="before">До</slot></div>
    <div class="ba-layer ba-after"><slot name="after">После</slot></div>
    <div class="ba-divider" aria-hidden="true" />
    <input v-model.number="position" type="range" min="0" max="100" class="ba-range" aria-label="Граница сравнения до и после">
  </div>
</template>
