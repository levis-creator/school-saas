<script setup lang="ts">
import { ref } from 'vue'
import type { CreateSchoolResponse } from '~/features/platform-schools/domain/types'

definePageMeta({
  permission: 'platform.schools.write'
})

useSeoMeta({
  title: 'Create school — Soma Platform Admin'
})

const created = ref<CreateSchoolResponse | null>(null)
const wizardKey = ref(0)

function onCreated(response: CreateSchoolResponse) {
  created.value = response
}

function reset() {
  created.value = null
  // Force-remount the wizard so all reactive form state resets without us
  // having to expose a `reset()` method through every step.
  wizardKey.value += 1
}
</script>

<template>
  <UDashboardPanel id="schools-new">
    <template #header>
      <UDashboardNavbar title="Create school">
        <template #leading>
          <UDashboardSidebarCollapse />
        </template>
      </UDashboardNavbar>
    </template>

    <template #body>
      <section class="flex flex-col gap-4 max-w-2xl">
        <AppPageHeader
          title="Create school"
          description="Set up a tenant on behalf of a customer. The owner receives an invite email and chooses their password on first sign-in."
        />

        <CreateSchoolSuccessCard
          v-if="created"
          :response="created"
          :on-create-another="reset"
        />

        <CreateSchoolWizard
          v-else
          :key="wizardKey"
          @created="onCreated"
        />
      </section>
    </template>
  </UDashboardPanel>
</template>
