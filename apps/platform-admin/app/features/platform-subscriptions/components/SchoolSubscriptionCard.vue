<script setup lang="ts">
import { computed } from 'vue'
import { format, parseISO } from 'date-fns'
import type { PlatformSubscription } from '~/features/platform-subscriptions/domain/types'
import { SubscriptionStatus } from '~/features/platform-subscriptions/domain/types'

const props = defineProps<{
  subscription: PlatformSubscription
  canManage: boolean
}>()

const emit = defineEmits<{
  changeTier: []
  cancel: []
}>()

const moneyFormatter = new Intl.NumberFormat('en-KE', {
  style: 'currency',
  currency: 'KES',
  maximumFractionDigits: 0
})

const priceLabel = computed(() => moneyFormatter.format(props.subscription.monthlyPriceKes))

const periodEndLabel = computed(() => {
  if (!props.subscription.currentPeriodEndsAt) return '—'
  try {
    return format(parseISO(props.subscription.currentPeriodEndsAt), 'd MMM yyyy')
  } catch {
    return props.subscription.currentPeriodEndsAt
  }
})

const canChangeTier = computed(() =>
  props.subscription.status !== SubscriptionStatus.Cancelled)
const canCancel = computed(() =>
  props.subscription.status !== SubscriptionStatus.Cancelled)
</script>

<template>
  <UCard>
    <template #header>
      <div class="flex items-start justify-between gap-3 flex-wrap">
        <div>
          <h2 class="text-base font-semibold">
            {{ subscription.tierName }}
          </h2>
          <p class="text-sm text-muted font-mono">
            {{ subscription.tierSlug }}
          </p>
        </div>
        <SubscriptionStatusBadge :status="subscription.status" />
      </div>
    </template>

    <dl class="grid grid-cols-2 gap-4 text-sm">
      <div>
        <dt class="text-muted text-xs uppercase">
          Price
        </dt>
        <dd class="text-highlighted font-medium">
          {{ priceLabel }} / month
        </dd>
      </div>
      <div>
        <dt class="text-muted text-xs uppercase">
          Period ends
        </dt>
        <dd class="text-highlighted">
          {{ periodEndLabel }}
        </dd>
      </div>
      <div>
        <dt class="text-muted text-xs uppercase">
          Open invoices
        </dt>
        <dd>
          <NuxtLink
            :to="`/invoices?schoolId=${subscription.schoolId}`"
            class="text-highlighted font-medium hover:underline"
          >
            {{ subscription.openInvoicesCount }}
          </NuxtLink>
        </dd>
      </div>
    </dl>

    <template v-if="canManage" #footer>
      <div class="flex justify-end gap-2">
        <UButton
          color="error"
          variant="ghost"
          :disabled="!canCancel"
          @click="emit('cancel')"
        >
          Cancel subscription
        </UButton>
        <UButton
          color="primary"
          :disabled="!canChangeTier"
          icon="i-lucide-arrow-up-right"
          @click="emit('changeTier')"
        >
          Change tier
        </UButton>
      </div>
    </template>
  </UCard>
</template>
