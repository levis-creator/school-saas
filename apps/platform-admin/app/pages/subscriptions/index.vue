<script setup lang="ts">
import type { ListSubscriptionsParams } from '~/features/platform-subscriptions/application/ports'
import type { PlatformSubscription } from '~/features/platform-subscriptions/domain/types'
import { SubscriptionStatus } from '~/features/platform-subscriptions/domain/types'

definePageMeta({
  permission: 'platform.subscriptions.read'
})

useSeoMeta({
  title: 'Subscriptions — Soma Platform Admin'
})

const PAGE_SIZE = 25

const statusFilter = ref<SubscriptionStatus | null>(null)
const schoolFilter = ref<string | null>(null)

const params = computed<ListSubscriptionsParams>(() => ({
  page: page.value,
  pageSize: PAGE_SIZE,
  schoolId: schoolFilter.value ?? undefined,
  status: statusFilter.value ?? undefined
}))

const page = ref(1)
watch([statusFilter, schoolFilter], () => {
  page.value = 1
})

const {
  data,
  pending,
  error,
  refresh,
  createSubscription,
  changeSubscriptionTier,
  suspendSubscription,
  reactivateSubscription,
  cancelSubscription
} = usePlatformSubscriptions(params)

const canManage = useCan('platform.subscriptions.write')

const rows = computed(() => data.value ?? [])
const hasNext = computed(() => rows.value.length >= PAGE_SIZE)

const statusOptions = [
  { label: 'All statuses', value: null },
  { label: 'Trial', value: SubscriptionStatus.Trial },
  { label: 'Active', value: SubscriptionStatus.Active },
  { label: 'Past due', value: SubscriptionStatus.PastDue },
  { label: 'Suspended', value: SubscriptionStatus.Suspended },
  { label: 'Cancelled', value: SubscriptionStatus.Cancelled }
]

const createOpen = ref(false)
const changeTierOpen = ref(false)
const suspendOpen = ref(false)
const cancelOpen = ref(false)
const target = ref<PlatformSubscription | null>(null)

// `Promise` is not in template scope under strict typecheck, so noop helpers
// keep the dialog `on-confirm` bindings well-typed when `target` is null.
const noop = () => Promise.resolve()

function openCreate() {
  createOpen.value = true
}

function openChangeTier(sub: PlatformSubscription) {
  target.value = sub
  changeTierOpen.value = true
}
function openSuspend(sub: PlatformSubscription) {
  target.value = sub
  suspendOpen.value = true
}
function openCancel(sub: PlatformSubscription) {
  target.value = sub
  cancelOpen.value = true
}
async function reactivateRow(sub: PlatformSubscription) {
  await reactivateSubscription(sub.id)
}

function goToPage(next: number) {
  if (next < 1) return
  page.value = next
}
</script>

<template>
  <UDashboardPanel id="subscriptions">
    <template #header>
      <UDashboardNavbar title="Subscriptions">
        <template #leading>
          <UDashboardSidebarCollapse />
        </template>
        <template #right>
          <UButton
            v-if="canManage"
            icon="i-lucide-plus"
            color="primary"
            label="New subscription"
            @click="openCreate"
          />
        </template>
      </UDashboardNavbar>
    </template>

    <template #body>
      <section class="flex flex-col gap-4">
        <AppPageHeader
          title="Subscriptions"
          description="Every school's subscription record. Change tier, suspend, or onboard a new school onto a tier."
        />

        <div class="flex flex-wrap items-center gap-2">
          <div class="w-56">
            <SchoolSelect v-model="schoolFilter" placeholder="Any school" />
          </div>
          <div class="w-48">
            <USelectMenu
              v-model="statusFilter"
              :items="statusOptions"
              value-key="value"
              placeholder="Any status"
            />
          </div>
          <UButton
            icon="i-lucide-refresh-ccw"
            color="neutral"
            variant="ghost"
            size="xs"
            :loading="pending"
            @click="refresh()"
          >
            Refresh
          </UButton>
        </div>

        <AppErrorState
          v-if="error"
          title="Couldn't load subscriptions"
          :description="String(error)"
          @retry="refresh()"
        />

        <SubscriptionsTable
          :rows="rows"
          :pending="pending"
          :can-manage="canManage"
          @change-tier="openChangeTier"
          @suspend="openSuspend"
          @reactivate="reactivateRow"
          @cancel="openCancel"
        />

        <div v-if="rows.length > 0" class="flex items-center justify-between text-xs text-muted">
          <span>Page {{ page }}</span>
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

      <CreateSubscriptionDialog
        v-model:open="createOpen"
        :on-create="createSubscription"
      />

      <ChangeTierDialog
        v-model:open="changeTierOpen"
        :subscription="target"
        :on-change="(id, slug) => changeSubscriptionTier(id, { tierSlug: slug })"
      />

      <ReasonDialog
        v-model:open="suspendOpen"
        title="Suspend subscription"
        :description="target ? `Pause billing for ${target.schoolName}. The action is audit-logged.` : ''"
        confirm-label="Suspend"
        confirm-color="error"
        success-message="Subscription suspended"
        :on-confirm="(reason) => target ? suspendSubscription(target.id, { reason }) : noop()"
      />

      <ReasonDialog
        v-model:open="cancelOpen"
        title="Cancel subscription"
        :description="target ? `End ${target.schoolName}'s subscription. They will need a new one to continue.` : ''"
        confirm-label="Cancel subscription"
        confirm-color="error"
        success-message="Subscription cancelled"
        :on-confirm="(reason) => target ? cancelSubscription(target.id, { reason }) : noop()"
      />
    </template>
  </UDashboardPanel>
</template>
