<script setup lang="ts">
import { format, parseISO } from 'date-fns'
import type { PlatformInvoice } from '~/features/platform-invoices/domain/types'
import { InvoiceStatus } from '~/features/platform-invoices/domain/types'

defineProps<{
  rows: PlatformInvoice[]
  pending?: boolean
  canManage: boolean
}>()

const emit = defineEmits<{
  markPaid: [invoice: PlatformInvoice]
  void: [invoice: PlatformInvoice]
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

function canMarkPaid(i: PlatformInvoice) {
  return i.status === InvoiceStatus.Open || i.status === InvoiceStatus.Overdue
}
function canVoid(i: PlatformInvoice) {
  return i.status === InvoiceStatus.Open || i.status === InvoiceStatus.Overdue
}
</script>

<template>
  <UCard :ui="{ root: 'ring-default', body: 'p-0 sm:p-0' }">
    <AppLoading v-if="pending && rows.length === 0" :rows="3" />

    <AppEmptyState
      v-else-if="rows.length === 0"
      title="No invoices match"
      description="Try a wider date range, or clear the status filter."
      icon="i-lucide-receipt"
    />

    <table v-else class="w-full text-sm">
      <thead class="text-xs uppercase text-muted bg-elevated/40">
        <tr>
          <th class="text-start font-medium px-4 py-2">
            School
          </th>
          <th class="text-start font-medium px-4 py-2">
            Tier
          </th>
          <th class="text-end font-medium px-4 py-2">
            Amount
          </th>
          <th class="text-start font-medium px-4 py-2">
            Period
          </th>
          <th class="text-start font-medium px-4 py-2">
            Due
          </th>
          <th class="text-start font-medium px-4 py-2">
            Status
          </th>
          <th v-if="canManage" class="px-4 py-2 w-px" />
        </tr>
      </thead>
      <tbody>
        <tr
          v-for="row in rows"
          :key="row.id"
          class="border-t border-default hover:bg-elevated/20"
        >
          <td class="px-4 py-2">
            <NuxtLink :to="`/schools/${row.schoolId}`" class="font-medium text-highlighted hover:underline">
              {{ row.schoolName }}
            </NuxtLink>
            <div class="text-muted font-mono text-xs">
              {{ row.schoolSubdomain }}
            </div>
          </td>
          <td class="px-4 py-2 text-muted font-mono text-xs">
            {{ row.tierSlug }}
          </td>
          <td class="px-4 py-2 text-end text-highlighted font-medium">
            {{ money(row.amountKes) }}
          </td>
          <td class="px-4 py-2 text-muted">
            {{ dateLabel(row.billingPeriodStart) }} → {{ dateLabel(row.billingPeriodEnd) }}
          </td>
          <td class="px-4 py-2 text-muted">
            {{ dateLabel(row.dueDate) }}
          </td>
          <td class="px-4 py-2">
            <InvoiceStatusBadge :status="row.status" />
            <div v-if="row.paidAt" class="text-xs text-muted mt-1">
              Paid {{ dateLabel(row.paidAt) }}<span v-if="row.mpesaReceiptNumber"> · {{ row.mpesaReceiptNumber }}</span>
            </div>
          </td>
          <td v-if="canManage" class="px-4 py-2 text-end">
            <UDropdownMenu
              :items="[[
                { label: 'Mark paid', icon: 'i-lucide-check', disabled: !canMarkPaid(row), onSelect: () => emit('markPaid', row) },
                { label: 'Void', icon: 'i-lucide-x-circle', disabled: !canVoid(row), onSelect: () => emit('void', row) }
              ]]"
            >
              <UButton
                size="xs"
                color="neutral"
                variant="ghost"
                icon="i-lucide-more-horizontal"
              />
            </UDropdownMenu>
          </td>
        </tr>
      </tbody>
    </table>
  </UCard>
</template>
