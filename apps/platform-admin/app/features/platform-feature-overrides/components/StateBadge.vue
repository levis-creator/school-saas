<script setup lang="ts">
import type { FeatureOverrideState } from '~/features/platform-feature-overrides/domain/types'

defineProps<{
  state: FeatureOverrideState
}>()

type Color = 'neutral' | 'error' | 'success'

function color(s: FeatureOverrideState): Color {
  switch (s) {
    case 'Default': return 'neutral'
    case 'ForceDisabled': return 'error'
    case 'ForceEnabled': return 'success'
  }
}

function label(s: FeatureOverrideState): string {
  switch (s) {
    case 'Default': return 'Default'
    case 'ForceDisabled': return 'Force-disabled'
    case 'ForceEnabled': return 'Force-enabled'
  }
}
</script>

<template>
  <UBadge :color="color(state)" variant="subtle" size="sm">
    {{ label(state) }}
  </UBadge>
</template>
