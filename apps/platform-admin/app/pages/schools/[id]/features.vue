<script setup lang="ts">
import type { SchoolFeatureOverride } from '~/features/platform-school-feature-overrides/domain/types'
import type { UpsertSchoolFeatureOverrideInput } from '~/features/platform-school-feature-overrides/application/ports'

definePageMeta({
  permission: 'platform.features.read'
})

const route = useRoute()
const id = computed(() => String(route.params.id))

const { data: school } = usePlatformSchool(id)

const {
  data,
  pending,
  error,
  refresh,
  upsertSchoolFeatureOverride
} = useSchoolFeatureOverrides(id)

const canWrite = useCan('platform.features.write')

const rows = computed<SchoolFeatureOverride[]>(() => data.value ?? [])

useSeoMeta({
  title: computed(() => school.value
    ? `${school.value.name} features — Soma Platform Admin`
    : 'School features — Soma Platform Admin')
})

const toast = useToast()

const showDialog = ref(false)
const editing = ref<SchoolFeatureOverride | null>(null)
const dialogMode = ref<'disable' | 'edit-message'>('disable')

async function onToggle(row: SchoolFeatureOverride, enabled: boolean) {
  if (enabled) {
    try {
      await upsertSchoolFeatureOverride(row.featureCode, {
        state: 'Default',
        maintenanceMessage: null
      })
      toast.add({
        title: `${row.featureCode} reset to default`,
        color: 'success',
        icon: 'i-lucide-check-circle'
      })
    } catch {
      toast.add({
        title: `Couldn't update ${row.featureCode}`,
        description: 'Try again or refresh the page.',
        color: 'error',
        icon: 'i-lucide-circle-alert'
      })
    }
    return
  }
  editing.value = row
  dialogMode.value = 'disable'
  showDialog.value = true
}

function onEditMessage(row: SchoolFeatureOverride) {
  editing.value = row
  dialogMode.value = 'edit-message'
  showDialog.value = true
}

async function onSubmit(input: UpsertSchoolFeatureOverrideInput) {
  if (!editing.value) return
  const code = editing.value.featureCode
  await upsertSchoolFeatureOverride(code, input)
  toast.add({
    title: dialogMode.value === 'disable'
      ? `${code} disabled for this school`
      : `${code} maintenance message updated`,
    color: 'success',
    icon: 'i-lucide-check-circle'
  })
}
</script>

<template>
  <UDashboardPanel id="school-features">
    <template #header>
      <UDashboardNavbar :title="school?.name ? `${school.name} — features` : 'School features'">
        <template #leading>
          <UDashboardSidebarCollapse />
        </template>
      </UDashboardNavbar>
    </template>

    <template #body>
      <section class="flex flex-col gap-4">
        <NuxtLink
          :to="`/schools/${id}`"
          class="text-xs text-muted hover:text-highlighted flex items-center gap-1 w-fit"
        >
          <UIcon name="i-lucide-chevron-left" class="size-3" />
          Back to school
        </NuxtLink>

        <AppPageHeader
          title="Per-school feature overrides"
          description="Turn a feature off for just this school. Switched on means the school inherits the global override and its tier — no per-school override is in effect."
        />

        <AppErrorState
          v-if="error"
          title="Couldn't load feature overrides"
          :description="String(error)"
          @retry="refresh()"
        />

        <SchoolFeatureOverridesTable
          :rows="rows"
          :pending="pending"
          :can-write="canWrite"
          @toggle="onToggle"
          @edit-message="onEditMessage"
        />

        <SchoolFeatureOverrideEditDialog
          v-model:open="showDialog"
          :editing="editing"
          :mode="dialogMode"
          :on-submit-form="onSubmit"
        />
      </section>
    </template>
  </UDashboardPanel>
</template>
