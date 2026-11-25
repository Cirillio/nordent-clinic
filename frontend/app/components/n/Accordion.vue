<!-- Открывает ответы по запросу пациента. -->
<script setup lang="ts">
import { PhCaretDown } from '@phosphor-icons/vue'
import { AccordionRoot, AccordionItem, AccordionHeader, AccordionTrigger, AccordionContent } from 'reka-ui'
defineProps<{ items: { title: string; text: string }[] }>()
</script>

<template>
  <AccordionRoot type="single" collapsible class="accordion">
    <AccordionItem v-for="item in items" :key="item.title" :value="item.title">
      <AccordionHeader><AccordionTrigger class="kit-question">{{ item.title }} <PhCaretDown /></AccordionTrigger></AccordionHeader>
      <AccordionContent class="accordion-body">{{ item.text }}</AccordionContent>
    </AccordionItem>
  </AccordionRoot>
</template>
