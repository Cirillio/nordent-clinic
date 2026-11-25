<!-- Связывает переключатели разделов с их панелями. -->
<script setup lang="ts">
import { TabsRoot, TabsList, TabsTrigger, TabsContent } from 'reka-ui'
defineProps<{ items: string[]; label: string }>()
</script>

<template>
  <TabsRoot :default-value="items[0]">
    <TabsList class="tabs-line" :aria-label="label"><TabsTrigger v-for="item in items" :key="item" :value="item" class="tab-link">{{ item }}</TabsTrigger></TabsList>
    <TabsContent v-for="item in items" :key="item" :value="item" class="py-3"><slot :item="item" /></TabsContent>
  </TabsRoot>
</template>
