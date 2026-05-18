<script setup lang="ts">
defineProps<{
  title: string
  description?: string
}>()

defineEmits<{
  (e: 'retry'): void
}>()
</script>

<template>
  <UAlert
    color="error"
    variant="soft"
    icon="i-lucide-circle-alert"
    :title="title"
    :description="description"
    :actions="[
      { label: 'Retry', color: 'neutral', variant: 'outline', onClick: () => $emit('retry') }
    ]"
  />
</template>
