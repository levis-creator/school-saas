<script setup lang="ts">
import type { FeatureOverride } from '~/features/platform-feature-overrides/domain/types'
import type { UpdateFeatureOverrideInput } from '~/features/platform-feature-overrides/application/ports'

definePageMeta({
  permission: 'platform.features.read'
})

useSeoMeta({
  title: 'Feature Overrides — Soma Platform Admin'
})

const { data, pending, error, refresh, updateFeatureOverride } = usePlatformFeatureOverrides()
const canWrite = useCan('platform.features.write')

const rows = computed<FeatureOverride[]>(() => data.value ?? [])

const showForm = ref(false)
const editing = ref<FeatureOverride | null>(null)

function openEdit(row: FeatureOverride) {
  editing.value = row
  showForm.value = true
}

const toast = useToast()

async function onSubmit(input: UpdateFeatureOverrideInput) {
  if (!editing.value) return
  const code = editing.value.featureCode
  await updateFeatureOverride(code, input)
  const verb = input.state === 'Default'
    ? 'reset to default'
    : input.state === 'ForceDisabled'
      ? 'force-disabled'
      : 'force-enabled'
  toast.add({
    title: `${code} ${verb}`,
    color: 'success',
    icon: 'i-lucide-check-circle'
  })
}
</script>

<template>
  <UDashboardPanel id="features">
    <template #header>
      <UDashboardNavbar title="Feature overrides">
        <template #leading>
          <UDashboardSidebarCollapse />
        </template>
      </UDashboardNavbar>
    </template>

    <template #body>
      <section class="flex flex-col gap-4">
        <AppPageHeader
          title="Global feature overrides"
          description="Force-disable a feature for every school (kill switch) or force-enable it regardless of tier. Overrides win over subscription."
        />

        <AppErrorState
          v-if="error"
          title="Couldn't load feature overrides"
          :description="String(error)"
          @retry="refresh()"
        />

        <FeatureOverridesTable
          :rows="rows"
          :pending="pending"
          :can-write="canWrite"
          @edit="openEdit"
        />

        <FeatureOverrideEditDialog
          v-model:open="showForm"
          :editing="editing"
          :on-submit-form="onSubmit"
        />
      </section>
    </template>
  </UDashboardPanel>
</template>
