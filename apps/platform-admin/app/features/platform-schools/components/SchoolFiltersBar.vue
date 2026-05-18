<script setup lang="ts">
defineProps<{
  refreshing?: boolean
}>()

const search = defineModel<string>('search', { default: '' })

defineEmits<{
  (e: 'refresh'): void
}>()
</script>

<template>
  <div class="flex items-center justify-between gap-3 flex-wrap">
    <div class="flex items-center gap-2">
      <UInput
        v-model="search"
        icon="i-lucide-search"
        placeholder="Search by name or subdomain"
        size="sm"
        class="w-64"
      />
    </div>
    <div class="flex items-center gap-2">
      <UButton
        size="xs"
        color="neutral"
        variant="ghost"
        icon="i-lucide-refresh-cw"
        :loading="refreshing"
        @click="$emit('refresh')"
      >
        Refresh
      </UButton>
    </div>
  </div>
</template>
