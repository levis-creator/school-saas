<script setup lang="ts">
import type { AnnouncementSeverity } from '~/features/platform-announcements/domain/types'

defineProps<{
  severity: AnnouncementSeverity
}>()

type Color = 'info' | 'warning' | 'error'

function color(s: AnnouncementSeverity): Color {
  switch (s) {
    case 'Info': return 'info'
    case 'Warning': return 'warning'
    case 'Error': return 'error'
  }
}
</script>

<template>
  <UBadge :color="color(severity)" variant="subtle" size="sm">
    {{ severity }}
  </UBadge>
</template>
