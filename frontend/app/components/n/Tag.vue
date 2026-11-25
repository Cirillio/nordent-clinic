<!-- Позволяет включать и снимать фильтр. -->
<script setup lang="ts">
import { Toggle } from 'reka-ui'
const active = defineModel<boolean>({ default: false })
</script>

<template>
  <Toggle v-model="active" class="tag"><slot /></Toggle>
</template>
