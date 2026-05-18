<script setup lang="ts">
import { computed } from 'vue'
import type { InvoiceStatus } from '~/features/platform-invoices/domain/types'
import { InvoiceStatus as Status } from '~/features/platform-invoices/domain/types'

const props = defineProps<{
  refreshing?: boolean
}>()

const status = defineModel<InvoiceStatus | null>('status', { default: null })
const from = defineModel<string | null>('from', { default: null })
const to = defineModel<string | null>('to', { default: null })

// UInput[type=date] rejects null — bind to a string proxy that converts
// empty input back to null in the parent's model.
const fromInput = computed<string>({
  get: () => from.value ?? '',
  set: (v) => { from.value = v || null }
})
const toInput = computed<string>({
  get: () => to.value ?? '',
  set: (v) => { to.value = v || null }
})

const emit = defineEmits<{
  (e: 'refresh'): void
}>()

const statusOptions = [
  { label: 'All', value: null },
  { label: 'Open', value: Status.Open },
  { label: 'Overdue', value: Status.Overdue },
  { label: 'Paid', value: Status.Paid },
  { label: 'Voided', value: Status.Cancelled }
]

// Used to render the quick-filter chips as visually-toggled.
const activeQuickFilter = computed<string | null>(() => {
  if (status.value === Status.Open) return 'open'
  if (status.value === Status.Overdue) return 'overdue'
  if (status.value === Status.Paid && from.value && from.value !== '') return 'paidThisMonth'
  return null
})

function setQuickFilter(key: 'open' | 'overdue' | 'paidThisMonth' | 'all') {
  if (key === 'all') {
    status.value = null
    from.value = null
    to.value = null
    return
  }
  if (key === 'open') {
    status.value = Status.Open
    from.value = null
    to.value = null
    return
  }
  if (key === 'overdue') {
    status.value = Status.Overdue
    from.value = null
    to.value = null
    return
  }
  if (key === 'paidThisMonth') {
    const now = new Date()
    const start = new Date(now.getFullYear(), now.getMonth(), 1)
    status.value = Status.Paid
    from.value = start.toISOString().slice(0, 10)
    to.value = null
  }
}

defineExpose({ refreshing: props.refreshing })
</script>

<template>
  <div class="flex flex-col gap-3">
    <div class="flex items-center gap-2 flex-wrap">
      <UButton
        size="xs"
        :color="activeQuickFilter === null ? 'primary' : 'neutral'"
        :variant="activeQuickFilter === null ? 'soft' : 'ghost'"
        @click="setQuickFilter('all')"
      >
        All
      </UButton>
      <UButton
        size="xs"
        :color="activeQuickFilter === 'open' ? 'primary' : 'neutral'"
        :variant="activeQuickFilter === 'open' ? 'soft' : 'ghost'"
        @click="setQuickFilter('open')"
      >
        Open
      </UButton>
      <UButton
        size="xs"
        :color="activeQuickFilter === 'overdue' ? 'primary' : 'neutral'"
        :variant="activeQuickFilter === 'overdue' ? 'soft' : 'ghost'"
        @click="setQuickFilter('overdue')"
      >
        Overdue
      </UButton>
      <UButton
        size="xs"
        :color="activeQuickFilter === 'paidThisMonth' ? 'primary' : 'neutral'"
        :variant="activeQuickFilter === 'paidThisMonth' ? 'soft' : 'ghost'"
        @click="setQuickFilter('paidThisMonth')"
      >
        Paid this month
      </UButton>

      <div class="flex-1" />

      <UButton
        size="xs"
        color="neutral"
        variant="ghost"
        icon="i-lucide-refresh-cw"
        :loading="refreshing"
        @click="emit('refresh')"
      >
        Refresh
      </UButton>
    </div>

    <div class="flex items-end gap-3 flex-wrap">
      <UFormField label="Status" class="w-44">
        <USelect
          v-model="status"
          :items="statusOptions"
          size="sm"
        />
      </UFormField>
      <UFormField label="From" class="w-40">
        <UInput v-model="fromInput" type="date" size="sm" />
      </UFormField>
      <UFormField label="To" class="w-40">
        <UInput v-model="toInput" type="date" size="sm" />
      </UFormField>
    </div>
  </div>
</template>
