<script setup lang="ts">
import { computed, ref } from 'vue'
import { useRoute } from 'vue-router'
import { useBilling } from '~/features/billing/composables/useBilling'
import { featureLabel } from '~/features/upgrade-required/domain/types'
import type { PublicTier } from '~/features/billing/domain/types'

useSeoMeta({
  title: 'Upgrade subscription — Soma'
})

// Optional ?feature=feature:bulk_sms query param — set by the modal CTA so
// the user knows what they were trying to unlock. Used to mark the cheapest
// tier that includes the requested feature as "Recommended".
const route = useRoute()
const wantedFeature = computed(() => {
  const raw = route.query.feature
  return typeof raw === 'string' ? raw : null
})

const { subscription, tiers, switchTier } = useBilling()

const confirmOpen = ref(false)
const selectedTier = ref<PublicTier | null>(null)
const justSwitched = ref(false)
const toast = useToast()

const subState = computed(() => subscription.data.value ?? null)
const tierRows = computed(() => tiers.data.value ?? [])

// The cheapest active tier that includes the requested feature. If the user
// arrived without a ?feature, no tier is highlighted as recommended.
const recommendedSlug = computed(() => {
  if (!wantedFeature.value) return null
  const candidates = tierRows.value
    .filter(t => t.features.includes(wantedFeature.value!))
    .sort((a, b) => a.monthlyPriceKes - b.monthlyPriceKes)
  return candidates[0]?.slug ?? null
})

const loading = computed(() => subscription.pending.value || tiers.pending.value)
const hasError = computed(() => Boolean(subscription.error.value || tiers.error.value))

function pickTier(tier: PublicTier) {
  selectedTier.value = tier
  confirmOpen.value = true
}

async function confirmSwitch(slug: string) {
  await switchTier({ targetTierSlug: slug })
  justSwitched.value = true
  toast.add({
    title: 'Subscription updated',
    description: `You're now on the ${selectedTier.value?.name ?? slug} tier.`,
    color: 'success',
    icon: 'i-lucide-check-circle'
  })
}
</script>

<template>
  <div class="max-w-5xl mx-auto p-6 flex flex-col gap-6">
    <header class="flex flex-col gap-1">
      <h1 class="text-xl font-semibold text-highlighted">
        Upgrade your subscription
      </h1>
      <p class="text-sm text-muted">
        <template v-if="wantedFeature">
          You hit a feature gate on <span class="font-medium">{{ featureLabel(wantedFeature) }}</span>.
          Switch to a tier that includes it below.
        </template>
        <template v-else>
          Pick the tier that fits your school. Changes apply immediately and are billed pro-rata.
        </template>
      </p>
    </header>

    <div
      v-if="hasError"
      class="rounded-lg border border-error/30 bg-error/5 p-4 text-sm text-error"
    >
      Couldn't load tier information. Refresh the page or try again later.
    </div>

    <div v-if="loading" class="text-sm text-muted">
      Loading tiers…
    </div>

    <div v-else-if="tierRows.length > 0" class="grid grid-cols-1 md:grid-cols-3 gap-4">
      <TierComparisonCard
        v-for="tier in tierRows"
        :key="tier.slug"
        :tier="tier"
        :current="subState?.tierSlug === tier.slug"
        :recommended="recommendedSlug === tier.slug && subState?.tierSlug !== tier.slug"
        @select="pickTier"
      />
    </div>

    <div v-if="justSwitched" class="rounded-lg border border-success/30 bg-success/5 p-4 text-sm">
      <UIcon name="i-lucide-check-circle" class="text-success inline-block size-4 mr-1" />
      Your subscription is now on the {{ subState?.tierName }} tier.
      The new features are available immediately.
    </div>

    <ConfirmTierChangeDialog
      v-model:open="confirmOpen"
      :current="subState"
      :target="selectedTier"
      :on-confirm="confirmSwitch"
    />
  </div>
</template>
