<script setup lang="ts">
import { refDebounced } from '@vueuse/core'
import { describeAccessDenial } from '~/core/auth/useAccess'
import type { ListStudentsParams } from '~/features/students/domain/types'

useSeoMeta({ title: 'Students — Soma' })

// Gate the whole screen on the students feature + read permission. A 403/402
// would otherwise only surface after the data fetch; this shows a clean
// message up-front (and dogfoods the Phase-1 guard primitives).
const access = useAccess({ can: 'students.read', feature: 'feature:students' })

const PAGE_SIZE = 25
// Sentinel for the "no class filter" option. USelect (reka-ui) reserves the
// empty string to mean "cleared", so a SelectItem with value="" throws — use a
// non-empty token and map it back to null for the query.
const ALL_CLASSES = 'all'
const page = ref(1)
const searchInput = ref('')
const search = refDebounced(searchInput, 300)
const classId = ref(ALL_CLASSES)

// Reset to the first page whenever a filter changes, so the user isn't left on
// an out-of-range page after narrowing the result set.
watch([search, classId], () => {
  page.value = 1
})

const params = computed<ListStudentsParams>(() => ({
  page: page.value,
  pageSize: PAGE_SIZE,
  search: search.value,
  classId: classId.value === ALL_CLASSES ? null : classId.value
}))

const { data, pending, error, refresh } = useStudentsList(params)
const { data: classes } = useClasses()

const rows = computed(() => data.value?.items ?? [])
const total = computed(() => data.value?.totalItems ?? 0)

const classOptions = computed(() => [
  { label: 'All classes', value: ALL_CLASSES },
  ...(classes.value ?? []).map(c => ({ label: c.name, value: c.id }))
])
</script>

<template>
  <UDashboardPanel id="students">
    <template #header>
      <UDashboardNavbar title="Students">
        <template #leading>
          <UDashboardSidebarCollapse />
        </template>
        <template #right>
          <AccessButton
            can="students.write"
            feature="feature:students"
            to="/students/new"
            icon="i-lucide-plus"
            label="New student"
          />
        </template>
      </UDashboardNavbar>
    </template>

    <template #body>
      <div v-if="!access.allowed" class="flex flex-col items-center gap-2 py-16 text-center">
        <UIcon name="i-lucide-lock" class="size-8 text-muted" />
        <p class="text-sm font-medium text-highlighted">
          Students unavailable
        </p>
        <p class="text-sm text-muted">
          {{ access.reason ? describeAccessDenial(access.reason) : '' }}
        </p>
      </div>

      <div v-else class="flex flex-col gap-4">
        <div class="flex flex-col sm:flex-row gap-2 sm:items-center">
          <UInput
            v-model="searchInput"
            icon="i-lucide-search"
            placeholder="Search name or admission no."
            class="sm:max-w-xs w-full"
          />
          <USelect
            v-model="classId"
            :items="classOptions"
            placeholder="All classes"
            class="sm:w-48 w-full"
          />
          <div class="sm:ms-auto text-sm text-muted">
            {{ total }} {{ total === 1 ? 'student' : 'students' }}
          </div>
        </div>

        <UAlert
          v-if="error"
          color="error"
          variant="soft"
          icon="i-lucide-circle-alert"
          title="Couldn't load students"
          :description="String((error as Error)?.message ?? error)"
          :actions="[{ label: 'Retry', color: 'neutral', variant: 'outline', onClick: () => refresh() }]"
        />

        <StudentsTable v-else :rows="rows" :pending="pending" />

        <div v-if="total > PAGE_SIZE" class="flex justify-end">
          <UPagination
            v-model:page="page"
            :total="total"
            :items-per-page="PAGE_SIZE"
          />
        </div>
      </div>
    </template>
  </UDashboardPanel>
</template>
