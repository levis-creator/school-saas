<script setup lang="ts">
import { SchoolStatus, schoolStatusLabel } from '~/features/platform-schools/domain/types'

defineProps<{
  status: SchoolStatus
}>()

type Color = 'success' | 'warning' | 'error' | 'neutral'

function statusColor(status: SchoolStatus): Color {
  switch (status) {
    case SchoolStatus.Active: return 'success'
    case SchoolStatus.PendingVerification: return 'warning'
    case SchoolStatus.Suspended: return 'error'
    case SchoolStatus.Closed: return 'neutral'
    default: return 'neutral'
  }
}
</script>

<template>
  <UBadge :color="statusColor(status)" variant="subtle" size="sm">
    {{ schoolStatusLabel(status) }}
  </UBadge>
</template>
