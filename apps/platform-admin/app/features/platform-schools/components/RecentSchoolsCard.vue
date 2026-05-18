<script setup lang="ts">
import { formatDistanceToNow, parseISO } from 'date-fns'
import { SchoolStatus, schoolStatusLabel } from '~/features/platform-schools/domain/types'
import type { PlatformSchool } from '~/features/platform-schools/domain/types'

const { data, pending, error, refresh } = useRecentSchools(5)

type Color = 'success' | 'warning' | 'error' | 'neutral'

function statusColor(status: SchoolStatus): Color {
  switch (status) {
    case SchoolStatus.Active: return 'success'
    case SchoolStatus.PendingVerification: return 'warning'
    case SchoolStatus.Suspended: return 'error'
    case SchoolStatus.Closed: return 'neutral'
    default: return 'neutral'
  }
}

function age(iso: string): string {
  try {
    return formatDistanceToNow(parseISO(iso), { addSuffix: true })
  } catch {
    return iso
  }
}

const rows = computed<PlatformSchool[]>(() => data.value ?? [])
</script>

<template>
  <section class="flex flex-col gap-3">
    <div class="flex items-center justify-between">
      <h2 class="text-sm font-semibold text-highlighted">
        Recent schools
      </h2>
      <UButton
        size="xs"
        color="neutral"
        variant="ghost"
        icon="i-lucide-refresh-cw"
        :loading="pending"
        @click="refresh()"
      >
        Refresh
      </UButton>
    </div>

    <UAlert
      v-if="error"
      color="error"
      variant="soft"
      icon="i-lucide-circle-alert"
      title="Couldn't load schools"
      :description="String(error)"
    />

    <UCard :ui="{ root: 'ring-default', body: 'p-0 sm:p-0' }">
      <div v-if="pending && rows.length === 0" class="p-4 flex flex-col gap-2">
        <USkeleton v-for="i in 3" :key="i" class="h-10" />
      </div>

      <div v-else-if="rows.length === 0" class="p-6 text-sm text-muted text-center">
        No schools yet.
      </div>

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
            <td class="px-4 py-2 text-muted">
              {{ row.subdomain }}
            </td>
            <td class="px-4 py-2 text-muted capitalize">
              {{ row.tierSlug }}
            </td>
            <td class="px-4 py-2">
              <UBadge :color="statusColor(row.status)" variant="subtle" size="sm">
                {{ schoolStatusLabel(row.status) }}
              </UBadge>
            </td>
            <td class="px-4 py-2 text-muted">
              {{ age(row.createdAt) }}
            </td>
          </tr>
        </tbody>
      </table>
    </UCard>
  </section>
</template>
