<!-- Позволяет просматривать демонстрационные слайды без автовоспроизведения. -->
<script setup lang="ts">
const props = defineProps<{ items: { title: string; text: string }[]; label: string }>()
const index = ref(0)
const slide = computed(() => props.items[index.value] ?? props.items[0])
// Зацикливает навигацию на границах набора.
function move(step: number) {
  index.value = ((slide.value ? props.items.indexOf(slide.value) : 0) + step + props.items.length) % props.items.length
}
</script>

<template>
  <section v-if="slide" class="carousel" aria-roledescription="карусель" :aria-label="label">
    <div class="carousel-stage" aria-live="polite"><div class="carousel-slide" data-active="true">
      <span class="meta-label">{{ items.indexOf(slide) + 1 }} / {{ items.length }}</span>
      <div><h3 class="t-h2">{{ slide.title }}</h3><p>{{ slide.text }}</p></div>
    </div></div>
    <div class="carousel-bar"><span>{{ label }}</span><div class="cluster">
      <NButton variant="secondary" aria-label="Предыдущий слайд" @click="move(-1)">‹</NButton>
      <NButton variant="secondary" aria-label="Следующий слайд" @click="move(1)">›</NButton>
    </div></div>
  </section>
</template>
