<!-- Связывает поле с видимой подписью и сообщением валидации. -->
<script setup lang="ts">
defineOptions({ inheritAttrs: false })
defineProps<{ label: string; error?: string }>()
const value = defineModel<string>()
const id = useId()
</script>

<template>
  <div class="float-field">
    <input :id="id" v-model="value" v-bind="$attrs" class="input" placeholder=" "
      :aria-invalid="Boolean(error)" :aria-describedby="error ? id + '-error' : undefined">
    <label :for="id">{{ label }}</label>
    <small v-if="error" :id="id + '-error'" class="validation" role="alert">{{ error }}</small>
  </div>
</template>
