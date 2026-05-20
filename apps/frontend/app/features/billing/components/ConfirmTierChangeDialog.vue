<script setup lang="ts">
import { computed, ref, watch } from 'vue'
import type { PublicTier, SubscriptionState } from '~/features/billing/domain/types'

const props = defineProps<{
  current: SubscriptionState | null
  target: PublicTier | null
  onConfirm: (slug: string) => Promise<unknown>
}>()

const open = defineModel<boolean>('open', { default: false })

const submitting = ref(false)
const errorMessage = ref<string | null>(null)

const moneyFormatter = new Intl.NumberFormat('en-KE', {
  style: 'currency',
  currency: 'KES',
  maximumFractionDigits: 0
})

const isUpgrade = computed(() =>
  Boolean(props.current && props.target && props.target.monthlyPriceKes >= props.current.monthlyPriceKes))

const verb = computed(() => isUpgrade.value ? 'Upgrade' : 'Switch')

const priceDelta = computed(() => {
  if (!props.current || !props.target) return null
  const delta = props.target.monthlyPriceKes - props.current.monthlyPriceKes
  if (delta === 0) return null
  const sign = delta > 0 ? '+' : '−'
  return `${sign}${moneyFormatter.format(Math.abs(delta))} / month`
})

watch(open, (value) => {
  if (value) {
    errorMessage.value = null
  }
})

async function confirm() {
  if (!props.target) return
  submitting.value = true
  errorMessage.value = null
  try {
    await props.onConfirm(props.target.slug)
    open.value = false
  } catch (err: unknown) {
    const status = (err as { statusCode?: number, response?: { status?: number } })?.statusCode
      ?? (err as { response?: { status?: number } })?.response?.status
    if (status === 403) {
      errorMessage.value = 'You don\'t have permission to change the subscription tier.'
    } else if (status === 404) {
      errorMessage.value = 'That tier no longer exists. Refresh and try again.'
    } else if (status === 400) {
      errorMessage.value = 'The tier change was rejected. Check your account status and try again.'
    } else {
      errorMessage.value = 'Couldn\'t switch tiers. Please try again in a moment.'
    }
  } finally {
    submitting.value = false
  }
}
</script>

<template>
  <UModal
    v-model:open="open"
    :title="target ? `${verb} to ${target.name}?` : 'Switch tier'"
    :description="target && current
      ? `You're switching from ${current.tierName} to ${target.name}. The change applies immediately and is billed pro-rata.`
      : ''"
  >
    <template #body>
      <div class="flex flex-col gap-3">
        <div v-if="priceDelta" class="rounded-lg border border-default p-3 text-sm">
          <div class="text-muted text-xs uppercase mb-1">
            Monthly price change
          </div>
          <div class="font-medium" :class="isUpgrade ? 'text-warning' : 'text-success'">
            {{ priceDelta }}
          </div>
        </div>

        <UAlert
          v-if="errorMessage"
          color="error"
          variant="soft"
          :title="errorMessage"
          icon="i-lucide-circle-alert"
        />
      </div>
    </template>

    <template #footer>
      <div class="flex justify-end gap-2">
        <UButton
          color="neutral"
          variant="ghost"
          :disabled="submitting"
          @click="open = false"
        >
          Cancel
        </UButton>
        <UButton
          color="primary"
          :loading="submitting"
          :disabled="!target"
          @click="confirm"
        >
          {{ verb }}{{ target ? ` to ${target.name}` : '' }}
        </UButton>
      </div>
    </template>
  </UModal>
</template>
