<script setup lang="ts">
import { format, parseISO } from 'date-fns'
import type { SchoolFeatureOverride } from '~/features/platform-school-feature-overrides/domain/types'

defineProps<{
  rows: SchoolFeatureOverride[]
  pending?: boolean
  canWrite: boolean
}>()

defineEmits<{
  (e: 'toggle', row: SchoolFeatureOverride, enabled: boolean): void
  (e: 'edit-message', row: SchoolFeatureOverride): void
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
            Maintenance message
          </th>
          <th class="text-start font-medium px-4 py-2">
            Last updated
          </th>
          <th class="px-4 py-2 w-px" />
          <th class="text-end font-medium px-4 py-2 w-px whitespace-nowrap">
            Enabled
          </th>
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
          <td class="px-4 py-2 text-muted" :title="row.maintenanceMessage ?? ''">
            {{ truncate(row.maintenanceMessage) }}
          </td>
          <td class="px-4 py-2 text-muted text-xs">
            {{ shortDate(row.updatedAt) }}
          </td>
          <td class="px-4 py-2 text-end">
            <AccessButton
              v-if="row.state === 'ForceDisabled'"
              :can="'platform.features.write'"
              size="xs"
              color="neutral"
              variant="ghost"
              icon="i-lucide-pencil"
              :aria-label="`Edit maintenance message for ${row.featureCode}`"
              @click="$emit('edit-message', row)"
            />
          </td>
          <td class="px-4 py-2 text-end">
            <USwitch
              :model-value="row.state === 'Default'"
              :disabled="!canWrite"
              :aria-label="`Toggle ${row.featureCode} for this school`"
              @update:model-value="(next: boolean) => $emit('toggle', row, next)"
            />
          </td>
        </tr>
      </tbody>
    </table>
  </UCard>
</template>
