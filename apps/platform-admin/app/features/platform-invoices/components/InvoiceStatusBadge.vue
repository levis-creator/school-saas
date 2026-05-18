<script setup lang="ts">
import { InvoiceStatus, invoiceStatusLabel } from '~/features/platform-invoices/domain/types'

defineProps<{
  status: InvoiceStatus
}>()

type Color = 'success' | 'warning' | 'error' | 'neutral' | 'info'

function statusColor(status: InvoiceStatus): Color {
  switch (status) {
    case InvoiceStatus.Paid: return 'success'
    case InvoiceStatus.Open: return 'info'
    case InvoiceStatus.Overdue: return 'warning'
    case InvoiceStatus.Cancelled: return 'neutral'
    default: return 'neutral'
  }
}
</script>

<template>
  <UBadge :color="statusColor(status)" variant="subtle" size="sm">
    {{ invoiceStatusLabel(status) }}
  </UBadge>
</template>
