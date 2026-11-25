<!-- Обеспечивает выбор услуги с клавиатуры. -->
<script setup lang="ts">
import { PhCaretDown } from '@phosphor-icons/vue'
import { SelectRoot, SelectTrigger, SelectValue, SelectPortal, SelectContent, SelectViewport, SelectItem, SelectItemText } from 'reka-ui'
defineProps<{ label: string; options: string[] }>()
const value = defineModel<string>()
const id = useId()
</script>

<template>
  <div class="field">
    <label :id="id">{{ label }}</label>
    <SelectRoot v-model="value">
      <SelectTrigger class="select cluster" :aria-labelledby="id"><SelectValue placeholder="Выберите вариант" /> <PhCaretDown /></SelectTrigger>
      <SelectPortal><SelectContent position="popper" class="kit-menu">
        <SelectViewport><SelectItem v-for="item in options" :key="item" :value="item" class="menu-item">
          <SelectItemText>{{ item }}</SelectItemText>
        </SelectItem></SelectViewport>
      </SelectContent></SelectPortal>
    </SelectRoot>
  </div>
</template>
