<script setup lang="ts">
import { format, parseISO } from 'date-fns'
import type { FeatureOverride } from '~/features/platform-feature-overrides/domain/types'

defineProps<{
  rows: FeatureOverride[]
  pending?: boolean
  canWrite: boolean
}>()

defineEmits<{
  (e: 'edit', row: FeatureOverride): void
}>()

function shortDate(iso: string | null): string {
  if (!iso) return '—'
  try {
    return format(parseISO(iso), 'd MMM yyyy HH:mm')
  } catch {
    return iso
  }
}

function truncate(text: string | null, n = 80): string {
  if (!text) return '—'
  return text.length > n ? `${text.slice(0, n - 1)}…` : text
}
</script>

<template>
  <UCard :ui="{ root: 'ring-default', body: 'p-0 sm:p-0' }">
    <AppLoading v-if="pending && rows.length === 0" :rows="3" />

    <AppEmptyState
      v-else-if="rows.length === 0"
      title="No features registered"
      description="Check SomaFeatures.cs and restart the API to run the catalog sync."
      icon="i-lucide-toggle-left"
    />

    <table v-else class="w-full text-sm">
      <thead class="text-xs uppercase text-muted bg-elevated/40">
        <tr>
          <th class="text-start font-medium px-4 py-2">
            Feature
          </th>
          <th class="text-start font-medium px-4 py-2">
            State
          </th>
          <th class="text-start font-medium px-4 py-2">
            Maintenance message
          </th>
          <th class="text-start font-medium px-4 py-2">
            Last updated
          </th>
          <th class="px-4 py-2 w-px" />
        </tr>
      </thead>
      <tbody>
        <tr
          v-for="row in rows"
          :key="row.featureCode"
          class="border-t border-default hover:bg-elevated/20"
        >
          <td class="px-4 py-2 text-highlighted">
            <code class="font-mono text-xs">{{ row.featureCode }}</code>
          </td>
          <td class="px-4 py-2">
            <StateBadge :state="row.state" />
          </td>
          <td class="px-4 py-2 text-muted" :title="row.maintenanceMessage ?? ''">
            {{ truncate(row.maintenanceMessage) }}
          </td>
          <td class="px-4 py-2 text-muted text-xs">
            {{ shortDate(row.updatedAt) }}
          </td>
          <td class="px-4 py-2 text-end">
            <UButton
              v-if="canWrite"
              size="xs"
              color="neutral"
              variant="ghost"
              icon="i-lucide-pencil"
              @click="$emit('edit', row)"
            >
              Edit
            </UButton>
          </td>
        </tr>
      </tbody>
    </table>
  </UCard>
</template>
