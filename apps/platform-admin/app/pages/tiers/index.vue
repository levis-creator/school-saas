<script setup lang="ts">
import type { CreateTierInput, PlatformTier, UpdateTierInput } from '~/features/platform-tiers/domain/types'

definePageMeta({
  permission: 'platform.tiers.read'
})

useSeoMeta({
  title: 'Subscription tiers — Soma Platform Admin'
})

const {
  data,
  pending,
  error,
  refresh,
  createTier,
  updateTier,
  setTierActive
} = usePlatformTiers()

const canManage = useCan('platform.tiers.write')

const rows = computed(() => data.value ?? [])

const showForm = ref(false)
const editing = ref<PlatformTier | null>(null)
const togglingId = ref<string | null>(null)

function openCreate() {
  editing.value = null
  showForm.value = true
}

function openEdit(row: PlatformTier) {
  editing.value = row
  showForm.value = true
}

async function onCreate(input: CreateTierInput) {
  await createTier(input)
}

async function onUpdate(id: string, input: UpdateTierInput) {
  await updateTier(id, input)
}

const toast = useToast()

async function onToggleActive(row: PlatformTier) {
  const willActivate = !row.isActive
  if (!willActivate) {
    // Stronger copy when schools are still attached — the deactivation is
    // allowed but the operator should know it leaves orphaned bills on a
    // hidden tier (locked: "allow with warning" per the design doc).
    const warning = row.schoolsCount > 0
      ? `Deactivate "${row.name}"?\n\n${row.schoolsCount} school(s) are currently on this tier. They keep working, but the tier will be hidden from the picker and rejected for new sign-ups. Existing subscriptions will keep generating invoices at the current price.`
      : `Deactivate "${row.name}"?\n\nExisting subscriptions on this tier keep working, but it will be hidden from the picker and rejected for new sign-ups.`
    if (!confirm(warning)) {
      return
    }
  }
  togglingId.value = row.id
  try {
    await setTierActive(row.id, willActivate)
    toast.add({
      title: willActivate ? 'Tier activated' : 'Tier deactivated',
      color: 'success',
      icon: 'i-lucide-check-circle'
    })
  } catch (err: unknown) {
    const status = (err as { statusCode?: number })?.statusCode
    const message = status === 404
      ? 'Tier no longer exists.'
      : status === 403
        ? 'You don\'t have permission to manage tiers.'
        : 'Action failed. Please try again.'
    toast.add({ title: 'Action failed', description: message, color: 'error', icon: 'i-lucide-circle-alert' })
  } finally {
    togglingId.value = null
  }
}
</script>

<template>
  <UDashboardPanel id="tiers">
    <template #header>
      <UDashboardNavbar title="Subscription tiers">
        <template #leading>
          <UDashboardSidebarCollapse />
        </template>
        <template #right>
          <UButton
            v-if="canManage"
            icon="i-lucide-plus"
            color="primary"
            label="New tier"
            @click="openCreate"
          />
        </template>
      </UDashboardNavbar>
    </template>

    <template #body>
      <section class="flex flex-col gap-4">
        <AppPageHeader
          title="Subscription tiers"
          description="The catalog of plans schools can subscribe to. Pricing and features flow to the public pricing page and the create-subscription dialog."
        />

        <div class="flex flex-wrap items-center gap-2">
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
          title="Couldn't load tiers"
          :description="String(error)"
          @retry="refresh()"
        />

        <TiersTable
          :rows="rows"
          :pending="pending"
          :can-manage="canManage"
          @edit="openEdit"
          @toggle-active="onToggleActive"
        />
      </section>

      <TierFormDialog
        v-model:open="showForm"
        :editing="editing"
        :on-create="onCreate"
        :on-update="onUpdate"
      />
    </template>
  </UDashboardPanel>
</template>
