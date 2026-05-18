<script setup lang="ts">
import { formatDistanceToNow, parseISO } from 'date-fns'
import type { PlatformSubscription } from '~/features/platform-subscriptions/domain/types'
import { SubscriptionStatus } from '~/features/platform-subscriptions/domain/types'

defineProps<{
  rows: PlatformSubscription[]
  pending?: boolean
  canManage: boolean
}>()

const emit = defineEmits<{
  changeTier: [sub: PlatformSubscription]
  suspend: [sub: PlatformSubscription]
  reactivate: [sub: PlatformSubscription]
  cancel: [sub: PlatformSubscription]
}>()

function age(iso: string): string {
  try {
    return formatDistanceToNow(parseISO(iso), { addSuffix: true })
  } catch {
    return iso
  }
}

function priceLabel(price: number): string {
  if (!Number.isFinite(price)) return '—'
  return `KES ${price.toLocaleString()} / mo`
}

function canSuspend(s: PlatformSubscription) {
  return s.status !== SubscriptionStatus.Suspended && s.status !== SubscriptionStatus.Cancelled
}
function canReactivate(s: PlatformSubscription) {
  return s.status === SubscriptionStatus.Suspended
}
function canCancel(s: PlatformSubscription) {
  return s.status !== SubscriptionStatus.Cancelled
}
</script>

<template>
  <UCard :ui="{ root: 'ring-default', body: 'p-0 sm:p-0' }">
    <AppLoading v-if="pending && rows.length === 0" :rows="3" />

    <AppEmptyState
      v-else-if="rows.length === 0"
      title="No subscriptions match"
      description="Create one for a school, or adjust the filters."
      icon="i-lucide-credit-card"
    />

    <table v-else class="w-full text-sm">
      <thead class="text-xs uppercase text-muted bg-elevated/40">
        <tr>
          <th class="text-start font-medium px-4 py-2">
            School
          </th>
          <th class="text-start font-medium px-4 py-2">
            Tier
          </th>
          <th class="text-start font-medium px-4 py-2">
            Price
          </th>
          <th class="text-start font-medium px-4 py-2">
            Status
          </th>
          <th class="text-start font-medium px-4 py-2">
            Started
          </th>
          <th class="text-start font-medium px-4 py-2">
            Period ends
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
              {{ row.schoolName }}
            </div>
            <div class="text-muted font-mono text-xs">
              {{ row.schoolSubdomain }}
            </div>
          </td>
          <td class="px-4 py-2">
            <div class="text-highlighted">
              {{ row.tierName }}
            </div>
            <div class="text-muted font-mono text-xs">
              {{ row.tierSlug }}
            </div>
          </td>
          <td class="px-4 py-2 text-muted">
            {{ priceLabel(row.monthlyPriceKes) }}
          </td>
          <td class="px-4 py-2">
            <SubscriptionStatusBadge :status="row.status" />
          </td>
          <td class="px-4 py-2 text-muted">
            {{ age(row.startedAt) }}
          </td>
          <td class="px-4 py-2 text-muted">
            {{ row.currentPeriodEndsAt ? age(row.currentPeriodEndsAt) : '—' }}
          </td>
          <td v-if="canManage" class="px-4 py-2 text-end">
            <UDropdownMenu
              :items="[
                [
                  { label: 'Change tier', icon: 'i-lucide-arrow-up-right', onSelect: () => emit('changeTier', row) }
                ],
                [
                  canReactivate(row)
                    ? { label: 'Reactivate', icon: 'i-lucide-play', onSelect: () => emit('reactivate', row) }
                    : { label: 'Suspend', icon: 'i-lucide-pause', disabled: !canSuspend(row), onSelect: () => emit('suspend', row) },
                  { label: 'Cancel', icon: 'i-lucide-x-circle', disabled: !canCancel(row), onSelect: () => emit('cancel', row) }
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
