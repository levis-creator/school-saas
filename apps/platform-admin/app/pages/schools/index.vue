<script setup lang="ts">
import type { ListSchoolsParams } from '~/features/platform-schools/application/ports'
import { useCan } from '~/core/auth/useCan'

definePageMeta({
  permission: 'platform.schools.read'
})

const canCreate = useCan('platform.schools.write')

useSeoMeta({
  title: 'Schools — Soma Platform Admin'
})

const PAGE_SIZE = 25

const params = ref<ListSchoolsParams>({ page: 1, pageSize: PAGE_SIZE, search: '' })
const { data, pending, error, refresh } = usePlatformSchools(params)

const search = ref('')
let debounceHandle: ReturnType<typeof setTimeout> | undefined
watch(search, (value) => {
  clearTimeout(debounceHandle)
  debounceHandle = setTimeout(() => {
    params.value = { ...params.value, page: 1, search: value.trim() || undefined }
  }, 250)
})

const rows = computed(() => data.value ?? [])
const page = computed(() => params.value.page ?? 1)
const hasNext = computed(() => rows.value.length >= PAGE_SIZE)

function goToPage(next: number) {
  if (next < 1) return
  params.value = { ...params.value, page: next }
}
</script>

<template>
  <UDashboardPanel id="schools">
    <template #header>
      <UDashboardNavbar title="Schools">
        <template #leading>
          <UDashboardSidebarCollapse />
        </template>
      </UDashboardNavbar>
    </template>

    <template #body>
      <section class="flex flex-col gap-4">
        <AppPageHeader
          title="Schools"
          description="Every tenant on the platform. Open a school for full details and admin actions."
        >
          <template #actions>
            <UButton
              v-if="canCreate"
              to="/schools/new"
              icon="i-lucide-plus"
              color="primary"
            >
              New school
            </UButton>
          </template>
        </AppPageHeader>

        <SchoolFiltersBar
          v-model:search="search"
          :refreshing="pending"
          @refresh="refresh()"
        />

        <AppErrorState
          v-if="error"
          title="Couldn't load schools"
          :description="String(error)"
          @retry="refresh()"
        />

        <SchoolsTable :rows="rows" :pending="pending" />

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
    </template>
  </UDashboardPanel>
</template>
