<script setup lang="ts">
defineProps<{
  title: string
  description?: string
  icon?: string
}>()
</script>

<template>
  <div class="flex flex-col items-center justify-center gap-3 py-10 text-center">
    <UIcon
      :name="icon ?? 'i-lucide-inbox'"
      class="size-8 text-muted"
    />
    <div>
      <p class="text-sm font-medium text-highlighted">
        {{ title }}
      </p>
      <p v-if="description" class="text-xs text-muted mt-1">
        {{ description }}
      </p>
    </div>
    <slot />
  </div>
</template>
