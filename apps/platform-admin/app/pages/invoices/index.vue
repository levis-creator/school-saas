<script setup lang="ts">
import { computed, ref, watch } from 'vue'
import type { ListInvoicesParams } from '~/features/platform-invoices/application/ports'
import type {
  InvoiceStatus,
  MarkInvoicePaidInput,
  PlatformInvoice,
  VoidInvoiceInput
} from '~/features/platform-invoices/domain/types'
import { useCan } from '~/core/auth/useCan'
import { usePlatformInvoices } from '~/features/platform-invoices/composables/usePlatformInvoices'

definePageMeta({
  permission: 'platform.invoices.read'
})

useSeoMeta({
  title: 'Invoices — Soma Platform Admin'
})

const route = useRoute()

const PAGE_SIZE = 25

const page = ref(1)
const schoolFilter = ref<string | null>((route.query.schoolId as string | undefined) ?? null)
const statusFilter = ref<InvoiceStatus | null>(null)
const fromFilter = ref<string | null>(null)
const toFilter = ref<string | null>(null)

const params = computed<ListInvoicesParams>(() => ({
  page: page.value,
  pageSize: PAGE_SIZE,
  status: statusFilter.value,
  schoolId: schoolFilter.value,
  from: fromFilter.value,
  to: toFilter.value
}))

watch([statusFilter, schoolFilter, fromFilter, toFilter], () => {
  page.value = 1
})

const {
  data,
  pending,
  error,
  refresh,
  markInvoicePaid,
  voidInvoice
} = usePlatformInvoices(params)

const canManage = useCan('platform.invoices.write')

const rows = computed<PlatformInvoice[]>(() => data.value?.items ?? [])
const totalPages = computed(() => data.value?.totalPages ?? 0)
const hasNext = computed(() => page.value < totalPages.value)

const markPaidOpen = ref(false)
const voidOpen = ref(false)
const target = ref<PlatformInvoice | null>(null)

// `Promise` is not in template scope under strict typecheck.
const noopMarkPaid = (_input: MarkInvoicePaidInput) => Promise.resolve()
const noopVoid = (_input: VoidInvoiceInput) => Promise.resolve()

function openMarkPaid(invoice: PlatformInvoice) {
  target.value = invoice
  markPaidOpen.value = true
}
function openVoid(invoice: PlatformInvoice) {
  target.value = invoice
  voidOpen.value = true
}

function goToPage(next: number) {
  if (next < 1) return
  page.value = next
}

function invoiceLabel(invoice: PlatformInvoice | null): string {
  if (!invoice) return ''
  return `${invoice.schoolName} · ${invoice.billingPeriodStart}`
}
</script>

<template>
  <UDashboardPanel id="invoices">
    <template #header>
      <UDashboardNavbar title="Invoices">
        <template #leading>
          <UDashboardSidebarCollapse />
        </template>
      </UDashboardNavbar>
    </template>

    <template #body>
      <section class="flex flex-col gap-4">
        <AppPageHeader
          title="Invoices"
          description="Subscription invoices across every school. Mark paid manually for off-platform settlements, or void mistakes."
        />

        <div class="flex flex-wrap items-end gap-3">
          <div class="w-56">
            <UFormField label="School">
              <SchoolSelect v-model="schoolFilter" placeholder="Any school" />
            </UFormField>
          </div>
        </div>

        <InvoiceFiltersBar
          v-model:status="statusFilter"
          v-model:from="fromFilter"
          v-model:to="toFilter"
          :refreshing="pending"
          @refresh="refresh()"
        />

        <AppErrorState
          v-if="error"
          title="Couldn't load invoices"
          :description="String(error)"
          @retry="refresh()"
        />

        <InvoicesTable
          :rows="rows"
          :pending="pending"
          :can-manage="canManage"
          @mark-paid="openMarkPaid"
          @void="openVoid"
        />

        <div v-if="rows.length > 0" class="flex items-center justify-between text-xs text-muted">
          <span>Page {{ page }} of {{ totalPages || 1 }}</span>
          <div class="flex items-center gap-1">
            <UButton
              size="xs"
              color="neutral"
              variant="ghost"
              icon="i-lucide-chevron-left"
              :disabled="page <= 1"
              @click="goToPage(page - 1)"
            >
              Previous
            </UButton>
            <UButton
              size="xs"
              color="neutral"
              variant="ghost"
              icon="i-lucide-chevron-right"
              trailing
              :disabled="!hasNext"
              @click="goToPage(page + 1)"
            >
              Next
            </UButton>
          </div>
        </div>
      </section>

      <MarkInvoicePaidDialog
        v-model:open="markPaidOpen"
        :invoice-label="invoiceLabel(target)"
        :on-confirm="(input) => target ? markInvoicePaid(target.id, input) : noopMarkPaid(input)"
      />

      <ReasonDialog
        v-model:open="voidOpen"
        title="Void invoice"
        :description="target ? `Void ${invoiceLabel(target)}. The invoice is audit-logged as cancelled and excluded from billing.` : ''"
        confirm-label="Void invoice"
        confirm-color="error"
        success-message="Invoice voided"
        :on-confirm="(reason) => target ? voidInvoice(target.id, { reason }) : noopVoid({ reason })"
      />
    </template>
  </UDashboardPanel>
</template>
