<!-- Раскрывает пояснение рядом с исходным действием. -->
<script setup lang="ts">
import { PopoverRoot, PopoverTrigger, PopoverPortal, PopoverContent } from 'reka-ui'
defineProps<{ label: string }>()
</script>

<template>
  <PopoverRoot>
    <PopoverTrigger as-child><NButton variant="secondary">{{ label }}</NButton></PopoverTrigger>
    <PopoverPortal><PopoverContent class="kit-menu" :side-offset="6" :aria-label="label"><slot /></PopoverContent></PopoverPortal>
  </PopoverRoot>
</template>
