<script setup lang="ts">
import type { PlatformTier } from '~/features/platform-tiers/domain/types'

defineProps<{
  rows: PlatformTier[]
  pending?: boolean
  canManage: boolean
}>()

const emit = defineEmits<{
  edit: [tier: PlatformTier]
  toggleActive: [tier: PlatformTier]
}>()

function priceLabel(price: number): string {
  if (!Number.isFinite(price)) return '—'
  return `KES ${price.toLocaleString()} / mo`
}

// null = no cap on that dimension. Displayed as the literal "∞" to match how
// the form renders the Unlimited switch state at a glance.
function capLabel(cap: number | null): string {
  return cap == null ? '∞' : cap.toLocaleString()
}
</script>

<template>
  <UCard :ui="{ root: 'ring-default', body: 'p-0 sm:p-0' }">
    <AppLoading v-if="pending && rows.length === 0" :rows="3" />

    <AppEmptyState
      v-else-if="rows.length === 0"
      title="No tiers yet"
      description="Create one to start onboarding schools onto a plan."
      icon="i-lucide-layers"
    />

    <table v-else class="w-full text-sm">
      <thead class="text-xs uppercase text-muted bg-elevated/40">
        <tr>
          <th class="text-start font-medium px-4 py-2">
            Tier
          </th>
          <th class="text-start font-medium px-4 py-2">
            Price
          </th>
          <th class="text-start font-medium px-4 py-2">
            Features
          </th>
          <th class="text-start font-medium px-4 py-2">
            Caps
          </th>
          <th class="text-start font-medium px-4 py-2">
            Schools
          </th>
          <th class="text-start font-medium px-4 py-2">
            Sort
          </th>
          <th class="text-start font-medium px-4 py-2">
            Status
          </th>
          <th v-if="canManage" class="px-4 py-2 w-px" />
        </tr>
      </thead>
      <tbody>
        <tr
          v-for="row in rows"
          :key="row.id"
          class="border-t border-default hover:bg-elevated/20"
        >
          <td class="px-4 py-2">
            <div class="font-medium text-highlighted">
              {{ row.name }}
            </div>
            <div class="text-muted font-mono text-xs">
              {{ row.slug }}
            </div>
          </td>
          <td class="px-4 py-2 text-muted">
            {{ priceLabel(row.monthlyPriceKes) }}
          </td>
          <td class="px-4 py-2 text-muted">
            <span v-if="row.features.length === 0">—</span>
            <ul v-else class="list-disc pl-4 text-xs space-y-0.5">
              <li v-for="(feat, i) in row.features.slice(0, 3)" :key="i">
                {{ feat }}
              </li>
              <li v-if="row.features.length > 3" class="text-muted/70">
                +{{ row.features.length - 3 }} more
              </li>
            </ul>
          </td>
          <td class="px-4 py-2 text-muted text-xs">
            <div class="flex items-center gap-1.5">
              <UIcon name="i-lucide-graduation-cap" class="size-3.5 text-muted/70" />
              <span class="font-mono">{{ capLabel(row.maxStudents) }}</span>
              <span class="text-muted/60 ml-2">·</span>
              <UIcon name="i-lucide-users" class="size-3.5 text-muted/70" />
              <span class="font-mono">{{ capLabel(row.maxStaff) }}</span>
            </div>
          </td>
          <td class="px-4 py-2 text-muted font-mono text-xs">
            {{ row.schoolsCount }}
          </td>
          <td class="px-4 py-2 text-muted font-mono text-xs">
            {{ row.sortOrder }}
          </td>
          <td class="px-4 py-2">
            <UBadge
              :color="row.isActive ? 'success' : 'neutral'"
              variant="subtle"
              size="sm"
            >
              {{ row.isActive ? 'Active' : 'Inactive' }}
            </UBadge>
          </td>
          <td v-if="canManage" class="px-4 py-2 text-end">
            <UDropdownMenu
              :items="[
                [
                  { label: 'Edit', icon: 'i-lucide-pencil', onSelect: () => emit('edit', row) }
                ],
                [
                  row.isActive
                    ? { label: 'Deactivate', icon: 'i-lucide-power-off', onSelect: () => emit('toggleActive', row) }
                    : { label: 'Activate', icon: 'i-lucide-power', onSelect: () => emit('toggleActive', row) }
                ]
              ]"
            >
              <UButton
                size="xs"
                color="neutral"
                variant="ghost"
                icon="i-lucide-more-horizontal"
              />
            </UDropdownMenu>
          </td>
        </tr>
      </tbody>
    </table>
  </UCard>
</template>
