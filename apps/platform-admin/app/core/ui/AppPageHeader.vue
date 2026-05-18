<script setup lang="ts">
defineProps<{
  title: string
  description?: string
}>()
</script>

<template>
  <div class="flex items-start justify-between gap-4 flex-wrap">
    <div class="min-w-0">
      <h1 class="text-lg font-semibold text-highlighted truncate">
        {{ title }}
      </h1>
      <p v-if="description" class="text-sm text-muted">
        {{ description }}
      </p>
    </div>
    <div class="flex items-center gap-2">
      <slot name="actions" />
    </div>
  </div>
</template>
