<!-- Поясняет термин при наведении и фокусе клавиатуры. -->
<script setup lang="ts">
import { TooltipProvider, TooltipRoot, TooltipTrigger, TooltipPortal, TooltipContent } from 'reka-ui'
defineProps<{ label: string }>()
</script>

<template>
  <TooltipProvider :delay-duration="200">
    <TooltipRoot>
      <TooltipTrigger class="tip-trigger">{{ label }}</TooltipTrigger>
      <TooltipPortal><TooltipContent class="kit-menu" :side-offset="8"><slot /></TooltipContent></TooltipPortal>
    </TooltipRoot>
  </TooltipProvider>
</template>
