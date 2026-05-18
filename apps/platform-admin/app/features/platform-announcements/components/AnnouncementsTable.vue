<script setup lang="ts">
import { format, parseISO } from 'date-fns'
import type { Announcement } from '~/features/platform-announcements/domain/types'

defineProps<{
  rows: Announcement[]
  pending?: boolean
  canWrite: boolean
  busyId?: string | null
}>()

defineEmits<{
  (e: 'edit' | 'delete', row: Announcement): void
}>()

function shortDate(iso: string | null): string {
  if (!iso) return '—'
  try {
    return format(parseISO(iso), 'd MMM yyyy HH:mm')
  } catch {
    return iso
  }
}

function truncate(text: string, n = 80): string {
  return text.length > n ? `${text.slice(0, n - 1)}…` : text
}
</script>

<template>
  <UCard :ui="{ root: 'ring-default', body: 'p-0 sm:p-0' }">
    <AppLoading v-if="pending && rows.length === 0" :rows="3" />

    <AppEmptyState
      v-else-if="rows.length === 0"
      title="No announcements yet"
      description="Drafts and inactive entries also live here once created."
      icon="i-lucide-megaphone-off"
    />

    <table v-else class="w-full text-sm">
      <thead class="text-xs uppercase text-muted bg-elevated/40">
        <tr>
          <th class="text-start font-medium px-4 py-2">
            Severity
          </th>
          <th class="text-start font-medium px-4 py-2">
            Audience
          </th>
          <th class="text-start font-medium px-4 py-2">
            Message
          </th>
          <th class="text-start font-medium px-4 py-2">
            Window
          </th>
          <th class="text-start font-medium px-4 py-2">
            Active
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
          <td class="px-4 py-2">
            <SeverityBadge :severity="row.severity" />
          </td>
          <td class="px-4 py-2">
            <AudienceBadge :audience="row.audience" />
          </td>
          <td class="px-4 py-2 text-highlighted">
            {{ truncate(row.message) }}
          </td>
          <td class="px-4 py-2 text-muted text-xs">
            <div>{{ shortDate(row.startsAt) }}</div>
            <div>→ {{ shortDate(row.endsAt) }}</div>
          </td>
          <td class="px-4 py-2">
            <UBadge :color="row.isActive ? 'success' : 'neutral'" variant="subtle" size="sm">
              {{ row.isActive ? 'Active' : 'Draft' }}
            </UBadge>
          </td>
          <td class="px-4 py-2 text-end">
            <div v-if="canWrite" class="flex items-center justify-end gap-1">
              <UButton
                size="xs"
                color="neutral"
                variant="ghost"
                icon="i-lucide-pencil"
                @click="$emit('edit', row)"
              >
                Edit
              </UButton>
              <UButton
                size="xs"
                color="error"
                variant="ghost"
                icon="i-lucide-trash-2"
                :loading="busyId === row.id"
                @click="$emit('delete', row)"
              >
                Delete
              </UButton>
            </div>
          </td>
        </tr>
      </tbody>
    </table>
  </UCard>
</template>
