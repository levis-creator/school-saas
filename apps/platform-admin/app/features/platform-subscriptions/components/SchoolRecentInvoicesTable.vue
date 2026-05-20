<script setup lang="ts">
import { format, parseISO } from 'date-fns'
import type { SchoolRecentInvoice } from '~/features/platform-subscriptions/domain/types'
import { InvoiceStatus, invoiceStatusLabel } from '~/features/platform-invoices/domain/types'

defineProps<{
  invoices: SchoolRecentInvoice[]
  schoolId: string
}>()

const moneyFormatter = new Intl.NumberFormat('en-KE', {
  style: 'currency',
  currency: 'KES',
  maximumFractionDigits: 0
})

function money(value: number): string {
  return Number.isFinite(value) ? moneyFormatter.format(value) : '—'
}

function dateLabel(iso: string): string {
  try {
    return format(parseISO(iso), 'd MMM yyyy')
  } catch {
    return iso
  }
}

type Color = 'success' | 'warning' | 'error' | 'neutral' | 'info'
function color(status: number): Color {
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
  <UCard :ui="{ root: 'ring-default', body: 'p-0 sm:p-0' }">
    <template #header>
      <div class="flex items-center justify-between gap-3">
        <h3 class="text-sm font-semibold">
          Recent invoices
        </h3>
        <UButton
          :to="`/invoices?schoolId=${schoolId}`"
          size="xs"
          color="neutral"
          variant="ghost"
          icon="i-lucide-arrow-up-right"
          trailing
        >
          Full history
        </UButton>
      </div>
    </template>

    <AppEmptyState
      v-if="invoices.length === 0"
      title="No invoices yet"
      description="The renewal job issues the first invoice when the trial period ends."
      icon="i-lucide-receipt"
    />

    <table v-else class="w-full text-sm">
      <thead class="text-xs uppercase text-muted bg-elevated/40">
        <tr>
          <th class="text-start font-medium px-4 py-2">
            Period
          </th>
          <th class="text-end font-medium px-4 py-2">
            Amount
          </th>
          <th class="text-start font-medium px-4 py-2">
            Due
          </th>
          <th class="text-start font-medium px-4 py-2">
            Status
          </th>
        </tr>
      </thead>
      <tbody>
        <tr
          v-for="invoice in invoices"
          :key="invoice.id"
          class="border-t border-default hover:bg-elevated/20"
        >
          <td class="px-4 py-2 text-muted">
            {{ dateLabel(invoice.billingPeriodStart) }} → {{ dateLabel(invoice.billingPeriodEnd) }}
          </td>
          <td class="px-4 py-2 text-end text-highlighted font-medium">
            {{ money(invoice.amountKes) }}
          </td>
          <td class="px-4 py-2 text-muted">
            {{ dateLabel(invoice.dueDate) }}
          </td>
          <td class="px-4 py-2">
            <UBadge :color="color(invoice.status)" variant="subtle" size="sm">
              {{ invoiceStatusLabel(invoice.status as InvoiceStatus) }}
            </UBadge>
            <div v-if="invoice.paidAt" class="text-xs text-muted mt-0.5">
              Paid {{ dateLabel(invoice.paidAt) }}
            </div>
          </td>
        </tr>
      </tbody>
    </table>
  </UCard>
</template>
