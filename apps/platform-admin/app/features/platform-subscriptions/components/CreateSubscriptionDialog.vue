<script setup lang="ts">
import * as z from 'zod'
import type { FormSubmitEvent } from '@nuxt/ui'
import type { CreateSubscriptionInput } from '~/features/platform-subscriptions/application/ports'
import { SubscriptionStatus } from '~/features/platform-subscriptions/domain/types'

const props = defineProps<{
  onCreate: (input: CreateSubscriptionInput) => Promise<unknown>
}>()

const open = defineModel<boolean>('open', { default: false })

const toast = useToast()
const { data: tiers, pending: tiersPending, refresh: refreshTiers } = useSubscriptionTiers()

const schema = z.object({
  schoolId: z.string().min(1, 'Pick a school'),
  tierSlug: z.string().min(1, 'Pick a tier'),
  status: z.union([z.literal(SubscriptionStatus.Trial), z.literal(SubscriptionStatus.Active)]),
  periodDays: z.number().int().min(1).max(365 * 5).nullable().optional()
})

type Form = z.output<typeof schema>

const state = reactive<Partial<Form>>({
  schoolId: '',
  tierSlug: '',
  status: SubscriptionStatus.Trial,
  periodDays: 30
})
const submitting = ref(false)
const errorMessage = ref<string | null>(null)

watch(open, (value) => {
  if (value) {
    state.schoolId = ''
    state.tierSlug = ''
    state.status = SubscriptionStatus.Trial
    state.periodDays = 30
    errorMessage.value = null
    refreshTiers()
  }
})

// Selected school id mirror so SchoolSelect (v-model) integrates with UForm state.
const selectedSchoolId = computed<string | null>({
  get: () => state.schoolId || null,
  set: (v) => { state.schoolId = v ?? '' }
})

const tierOptions = computed(() => (tiers.value ?? [])
  .filter(t => t.isActive)
  .map(t => ({
    label: `${t.name} — KES ${t.monthlyPriceKes.toLocaleString()}/mo`,
    value: t.slug
  })))

const statusOptions = [
  { label: 'Trial', value: SubscriptionStatus.Trial },
  { label: 'Active', value: SubscriptionStatus.Active }
]

async function onSubmit(event: FormSubmitEvent<Form>) {
  submitting.value = true
  errorMessage.value = null
  try {
    await props.onCreate({
      schoolId: event.data.schoolId,
      tierSlug: event.data.tierSlug,
      status: event.data.status,
      periodDays: event.data.periodDays ?? null
    })
    toast.add({
      title: 'Subscription created',
      color: 'success',
      icon: 'i-lucide-check-circle'
    })
    open.value = false
  } catch (err: unknown) {
    const status = (err as { statusCode?: number, response?: { status?: number } })?.statusCode
      ?? (err as { response?: { status?: number } })?.response?.status
    if (status === 404) {
      errorMessage.value = 'School or tier not found. They may have been removed.'
    } else if (status === 409) {
      errorMessage.value = 'This school already has an active subscription. Change its tier instead.'
    } else if (status === 403) {
      errorMessage.value = 'You don\'t have permission to create subscriptions.'
    } else if (status === 400) {
      errorMessage.value = 'The form values weren\'t accepted by the server. Check each field and try again.'
    } else {
      errorMessage.value = 'Unable to create the subscription. Please try again.'
    }
  } finally {
    submitting.value = false
  }
}
</script>

<template>
  <UModal
    v-model:open="open"
    title="Create subscription"
    description="Onboard an existing school onto a tier. Fails if the school already has a non-cancelled subscription."
  >
    <template #body>
      <UForm
        :schema="schema"
        :state="state"
        class="flex flex-col gap-4"
        @submit="onSubmit"
      >
        <UFormField label="School" name="schoolId" required>
          <SchoolSelect v-model="selectedSchoolId" placeholder="Pick a school" />
        </UFormField>

        <UFormField label="Tier" name="tierSlug" required>
          <USelectMenu
            v-model="state.tierSlug"
            :items="tierOptions"
            value-key="value"
            :loading="tiersPending"
            placeholder="Pick a tier"
          />
        </UFormField>

        <UFormField label="Initial status" name="status" required>
          <USelectMenu
            v-model="state.status"
            :items="statusOptions"
            value-key="value"
          />
        </UFormField>

        <UFormField
          label="Period length (days)"
          name="periodDays"
          hint="How long the first billing window lasts. Leave blank for no end date."
        >
          <UInputNumber
            v-model="state.periodDays"
            :min="1"
            :max="365 * 5"
            placeholder="30"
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
            label="Create"
          />
        </div>
      </UForm>
    </template>
  </UModal>
</template>
