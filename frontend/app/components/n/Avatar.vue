<!-- Сохраняет имя специалиста при отсутствии фотографии. -->
<script setup lang="ts">
import { AvatarRoot, AvatarImage, AvatarFallback } from 'reka-ui'
const props = defineProps<{ name: string; src?: string }>()
const initials = computed(() => props.name.split(/\s+/).slice(0, 2).map(part => part.charAt(0)).join(''))
</script>

<template>
  <AvatarRoot class="avatar-u" role="img" :aria-label="name">
    <AvatarImage v-if="src" :src="src" alt="" /><AvatarFallback>{{ initials }}</AvatarFallback>
  </AvatarRoot>
</template>
