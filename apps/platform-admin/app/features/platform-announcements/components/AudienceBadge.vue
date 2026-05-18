<script setup lang="ts">
import type { AnnouncementAudience } from '~/features/platform-announcements/domain/types'

defineProps<{
  audience: AnnouncementAudience
}>()

type Color = 'primary' | 'neutral' | 'warning'

function color(a: AnnouncementAudience): Color {
  switch (a) {
    case 'All': return 'primary'
    case 'Schools': return 'neutral'
    case 'Admins': return 'warning'
  }
}
</script>

<template>
  <UBadge :color="color(audience)" variant="soft" size="sm">
    {{ audience }}
  </UBadge>
</template>
