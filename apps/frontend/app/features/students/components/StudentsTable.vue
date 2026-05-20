<script setup lang="ts">
import { genderLabel } from '~/features/students/domain/types'
import type { StudentListItem } from '~/features/students/domain/types'

// Read-only roster table. Plain <table> in a UCard, matching the house style
// (see platform-admin InvoicesTable). Loading + empty states are inline since
// the tenant app has no shared App* state components.
defineProps<{
  rows: StudentListItem[]
  pending?: boolean
}>()
</script>

<template>
  <UCard :ui="{ root: 'ring-default', body: 'p-0 sm:p-0' }">
    <div v-if="pending && rows.length === 0" class="p-4 space-y-3">
      <USkeleton v-for="n in 5" :key="n" class="h-10 w-full" />
    </div>

    <div
      v-else-if="rows.length === 0"
      class="flex flex-col items-center gap-2 px-4 py-12 text-center"
    >
      <UIcon name="i-lucide-users" class="size-8 text-muted" />
      <p class="text-sm font-medium text-highlighted">
        No students found
      </p>
      <p class="text-sm text-muted">
        Try a different search or class filter.
      </p>
    </div>

    <table v-else class="w-full text-sm">
      <thead class="text-xs uppercase text-muted bg-elevated/40">
        <tr>
          <th class="text-start font-medium px-4 py-2">
            Name
          </th>
          <th class="text-start font-medium px-4 py-2">
            Class
          </th>
          <th class="text-start font-medium px-4 py-2">
            Gender
          </th>
          <th class="text-start font-medium px-4 py-2">
            Status
          </th>
        </tr>
      </thead>
      <tbody>
        <tr
          v-for="row in rows"
          :key="row.id"
          class="border-t border-default hover:bg-elevated/20"
        >
          <td class="px-4 py-2">
            <NuxtLink
              :to="`/students/${row.id}`"
              class="font-medium text-highlighted hover:underline"
            >
              {{ row.firstName }} {{ row.lastName }}
            </NuxtLink>
            <div class="text-muted font-mono text-xs">
              {{ row.admissionNumber }}
            </div>
          </td>
          <td class="px-4 py-2 text-muted">
            {{ row.currentClassName ?? '—' }}
          </td>
          <td class="px-4 py-2 text-muted">
            {{ genderLabel(row.gender) }}
          </td>
          <td class="px-4 py-2">
            <StudentStatusBadge :status="row.status" />
          </td>
        </tr>
      </tbody>
    </table>
  </UCard>
</template>
