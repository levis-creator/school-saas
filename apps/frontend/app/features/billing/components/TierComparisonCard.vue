<script setup lang="ts">
import { computed } from 'vue'
import type { PublicTier } from '~/features/billing/domain/types'
import { featureLabel } from '~/features/upgrade-required/domain/types'

const props = defineProps<{
  tier: PublicTier
  current: boolean
  recommended?: boolean
  busy?: boolean
}>()

defineEmits<{
  select: [tier: PublicTier]
}>()

const moneyFormatter = new Intl.NumberFormat('en-KE', {
  style: 'currency',
  currency: 'KES',
  maximumFractionDigits: 0
})

const priceLabel = computed(() => moneyFormatter.format(props.tier.monthlyPriceKes))

function capLabel(cap: number | null): string {
  return cap == null ? 'Unlimited' : cap.toLocaleString()
}
</script>

<template>
  <UCard
    :ui="{
      root: recommended
        ? 'ring-2 ring-primary'
        : current
          ? 'ring-1 ring-success'
          : 'ring-default'
    }"
  >
    <template #header>
      <div class="flex items-start justify-between gap-3">
        <div>
          <div class="flex items-center gap-2">
            <h3 class="text-base font-semibold text-highlighted">
              {{ tier.name }}
            </h3>
            <UBadge
              v-if="current"
              color="success"
              variant="subtle"
              size="sm"
            >
              Current
            </UBadge>
            <UBadge
              v-else-if="recommended"
              color="primary"
              variant="subtle"
              size="sm"
            >
              Recommended
            </UBadge>
          </div>
          <p class="text-xs text-muted font-mono mt-0.5">
            {{ tier.slug }}
          </p>
        </div>
        <div class="text-end">
          <div class="text-lg font-semibold text-highlighted">
            {{ priceLabel }}
          </div>
          <div class="text-xs text-muted">
            per month
          </div>
        </div>
      </div>
    </template>

    <div class="flex flex-col gap-3 text-sm">
      <dl class="grid grid-cols-2 gap-2 text-xs">
        <div>
          <dt class="text-muted">
            Students
          </dt>
          <dd class="font-medium">
            {{ capLabel(tier.maxStudents) }}
          </dd>
        </div>
        <div>
          <dt class="text-muted">
            Staff
          </dt>
          <dd class="font-medium">
            {{ capLabel(tier.maxStaff) }}
          </dd>
        </div>
      </dl>

      <div v-if="tier.features.length > 0">
        <div class="text-xs uppercase text-muted mb-1.5">
          Includes
        </div>
        <ul class="flex flex-col gap-1">
          <li
            v-for="feat in tier.features"
            :key="feat"
            class="flex items-center gap-1.5 text-sm"
          >
            <UIcon name="i-lucide-check" class="size-3.5 text-success" />
            {{ featureLabel(feat) }}
          </li>
        </ul>
      </div>
    </div>

    <template #footer>
      <UButton
        v-if="current"
        block
        color="neutral"
        variant="soft"
        disabled
        label="Your current plan"
      />
      <UButton
        v-else
        block
        :color="recommended ? 'primary' : 'neutral'"
        :variant="recommended ? 'solid' : 'subtle'"
        :loading="busy"
        @click="$emit('select', tier)"
      >
        Switch to {{ tier.name }}
      </UButton>
    </template>
  </UCard>
</template>
