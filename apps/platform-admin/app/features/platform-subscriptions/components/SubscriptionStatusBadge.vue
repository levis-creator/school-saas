<script setup lang="ts">
import { SubscriptionStatus, subscriptionStatusLabel } from '~/features/platform-subscriptions/domain/types'

defineProps<{
  status: SubscriptionStatus
}>()

type Color = 'success' | 'warning' | 'error' | 'neutral' | 'info'

function statusColor(status: SubscriptionStatus): Color {
  switch (status) {
    case SubscriptionStatus.Active: return 'success'
    case SubscriptionStatus.Trial: return 'info'
    case SubscriptionStatus.PastDue: return 'warning'
    case SubscriptionStatus.Suspended: return 'error'
    case SubscriptionStatus.Cancelled: return 'neutral'
    default: return 'neutral'
  }
}
</script>

<template>
  <UBadge :color="statusColor(status)" variant="subtle" size="sm">
    {{ subscriptionStatusLabel(status) }}
  </UBadge>
</template>
