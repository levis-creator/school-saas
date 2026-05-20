<script setup lang="ts">
import { computed } from 'vue'
import type { SubdomainAvailability } from '~/features/platform-schools/domain/types'
import { SubdomainAvailabilityReason } from '~/features/platform-schools/domain/types'

const props = defineProps<{
  availability: SubdomainAvailability | null
  checking: boolean
}>()

const display = computed(() => {
  if (props.checking) {
    return { color: 'neutral' as const, icon: 'i-lucide-loader-2', label: 'Checking…' }
  }
  if (!props.availability) {
    return null
  }
  if (props.availability.available) {
    return { color: 'success' as const, icon: 'i-lucide-check-circle', label: 'Available' }
  }
  switch (props.availability.reason) {
    case SubdomainAvailabilityReason.Taken:
      return { color: 'error' as const, icon: 'i-lucide-x-circle', label: 'Already taken' }
    case SubdomainAvailabilityReason.Reserved:
      return { color: 'warning' as const, icon: 'i-lucide-lock', label: 'Reserved' }
    case SubdomainAvailabilityReason.InvalidFormat:
      return { color: 'warning' as const, icon: 'i-lucide-circle-alert', label: 'Invalid format' }
    default:
      return { color: 'neutral' as const, icon: 'i-lucide-help-circle', label: 'Unknown' }
  }
})
</script>

<template>
  <UBadge
    v-if="display"
    :color="display.color"
    variant="soft"
    :icon="display.icon"
  >
    {{ display.label }}
  </UBadge>
</template>
