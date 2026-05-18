<script setup lang="ts">
defineProps<{
  label: string
  value: number | string | null | undefined
  icon: string
  hint?: string
  loading?: boolean
}>()
</script>

<template>
  <UCard :ui="{ root: 'ring-default' }">
    <div class="flex items-start justify-between gap-3">
      <div class="flex flex-col gap-1 min-w-0">
        <span class="text-xs font-medium text-muted uppercase tracking-wide truncate">
          {{ label }}
        </span>
        <span v-if="loading" class="text-2xl font-semibold text-default">
          <USkeleton class="h-7 w-16" />
        </span>
        <span v-else class="text-2xl font-semibold text-highlighted">
          {{ value ?? '—' }}
        </span>
        <span v-if="hint" class="text-xs text-muted">
          {{ hint }}
        </span>
      </div>
      <div class="rounded-lg bg-primary/10 p-2 text-primary shrink-0">
        <UIcon :name="icon" class="size-5" />
      </div>
    </div>
  </UCard>
</template>
