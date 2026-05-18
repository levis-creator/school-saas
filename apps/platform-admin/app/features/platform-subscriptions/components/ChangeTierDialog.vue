<script setup lang="ts">
import * as z from 'zod'
import type { FormSubmitEvent } from '@nuxt/ui'
import type { PlatformSubscription } from '~/features/platform-subscriptions/domain/types'

const props = defineProps<{
  subscription: PlatformSubscription | null
  onChange: (id: string, tierSlug: string) => Promise<unknown>
}>()

const open = defineModel<boolean>('open', { default: false })

const toast = useToast()
const { data: tiers, pending: tiersPending, refresh: refreshTiers } = useSubscriptionTiers()

const schema = z.object({
  tierSlug: z.string().min(1, 'Pick a tier')
})

type Form = z.output<typeof schema>

const state = reactive<Partial<Form>>({ tierSlug: '' })
const submitting = ref(false)
const errorMessage = ref<string | null>(null)

watch(open, (value) => {
  if (value) {
    state.tierSlug = props.subscription?.tierSlug ?? ''
    errorMessage.value = null
    refreshTiers()
  }
})

const tierOptions = computed(() => (tiers.value ?? [])
  .filter(t => t.isActive)
  .map(t => ({
    label: `${t.name} — KES ${t.monthlyPriceKes.toLocaleString()}/mo`,
    value: t.slug
  })))

async function onSubmit(event: FormSubmitEvent<Form>) {
  if (!props.subscription) return
  submitting.value = true
  errorMessage.value = null
  try {
    await props.onChange(props.subscription.id, event.data.tierSlug)
    toast.add({
      title: `Tier changed to ${event.data.tierSlug}`,
      color: 'success',
      icon: 'i-lucide-check-circle'
    })
    open.value = false
  } catch (err: unknown) {
    const status = (err as { statusCode?: number, response?: { status?: number } })?.statusCode
      ?? (err as { response?: { status?: number } })?.response?.status
    if (status === 404) {
      errorMessage.value = 'Subscription or tier not found.'
    } else if (status === 403) {
      errorMessage.value = 'You don\'t have permission to change tiers.'
    } else {
      errorMessage.value = 'Unable to change the tier. Please try again.'
    }
  } finally {
    submitting.value = false
  }
}
</script>

<template>
  <UModal
    v-model:open="open"
    title="Change subscription tier"
    :description="subscription ? `Move ${subscription.schoolName} (${subscription.schoolSubdomain}) onto a different tier.` : ''"
  >
    <template #body>
      <UForm
        :schema="schema"
        :state="state"
        class="flex flex-col gap-4"
        @submit="onSubmit"
      >
        <UFormField label="New tier" name="tierSlug" required>
          <USelectMenu
            v-model="state.tierSlug"
            :items="tierOptions"
            value-key="value"
            :loading="tiersPending"
          />
        </UFormField>

        <UAlert
          v-if="errorMessage"
          color="error"
          variant="soft"
          :title="errorMessage"
          icon="i-lucide-circle-alert"
        />

        <div class="flex justify-end gap-2 pt-1">
          <UButton
            color="neutral"
            variant="ghost"
            :disabled="submitting"
            @click="open = false"
          >
            Cancel
          </UButton>
          <UButton
            type="submit"
            color="primary"
            :loading="submitting"
            label="Change tier"
          />
        </div>
      </UForm>
    </template>
  </UModal>
</template>
