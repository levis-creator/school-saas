<script setup lang="ts">
import { formatDistanceToNow, parseISO } from 'date-fns'
import type { PlatformSchool } from '~/features/platform-schools/domain/types'

defineProps<{
  rows: PlatformSchool[]
  pending?: boolean
}>()

function age(iso: string): string {
  try {
    return formatDistanceToNow(parseISO(iso), { addSuffix: true })
  } catch {
    return iso
  }
}
</script>

<template>
  <UCard :ui="{ root: 'ring-default', body: 'p-0 sm:p-0' }">
    <AppLoading v-if="pending && rows.length === 0" :rows="3" />

    <AppEmptyState
      v-else-if="rows.length === 0"
      title="No schools match"
      description="Try clearing the search or check the next page."
      icon="i-lucide-school"
    />

    <table v-else class="w-full text-sm">
      <thead class="text-xs uppercase text-muted bg-elevated/40">
        <tr>
          <th class="text-start font-medium px-4 py-2">
            Name
          </th>
          <th class="text-start font-medium px-4 py-2">
            Subdomain
          </th>
          <th class="text-start font-medium px-4 py-2">
            Tier
          </th>
          <th class="text-start font-medium px-4 py-2">
            Status
          </th>
          <th class="text-start font-medium px-4 py-2">
            Created
          </th>
          <th class="px-4 py-2 w-px" />
        </tr>
      </thead>
      <tbody>
        <tr
          v-for="row in rows"
          :key="row.id"
          class="border-t border-default hover:bg-elevated/20"
        >
          <td class="px-4 py-2 font-medium text-highlighted">
            {{ row.name }}
          </td>
          <td class="px-4 py-2 text-muted font-mono text-xs">
            {{ row.subdomain }}
          </td>
          <td class="px-4 py-2 text-muted">
            {{ row.tierSlug }}
          </td>
          <td class="px-4 py-2">
            <SchoolStatusBadge :status="row.status" />
          </td>
          <td class="px-4 py-2 text-muted">
            {{ age(row.createdAt) }}
          </td>
          <td class="px-4 py-2 text-end">
            <UButton
              :to="`/schools/${row.id}`"
              size="xs"
              color="neutral"
              variant="ghost"
              icon="i-lucide-chevron-right"
              trailing
            >
              View
            </UButton>
          </td>
        </tr>
      </tbody>
    </table>
  </UCard>
</template>
