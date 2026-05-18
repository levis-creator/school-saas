<script setup lang="ts">
import * as z from 'zod'
import type { FormSubmitEvent } from '@nuxt/ui'
import type { FeatureOverride, FeatureOverrideState } from '~/features/platform-feature-overrides/domain/types'
import { FEATURE_OVERRIDE_STATES } from '~/features/platform-feature-overrides/domain/types'
import type { UpdateFeatureOverrideInput } from '~/features/platform-feature-overrides/application/ports'

const props = defineProps<{
  editing: FeatureOverride | null
  onSubmitForm: (input: UpdateFeatureOverrideInput) => Promise<unknown>
}>()

const open = defineModel<boolean>('open', { default: false })

const schema = z.object({
  state: z.enum(['Default', 'ForceDisabled', 'ForceEnabled']),
  maintenanceMessage: z.string().max(500, 'Max 500 characters')
}).superRefine((data, ctx) => {
  if (data.state === 'ForceDisabled' && data.maintenanceMessage.trim().length === 0) {
    ctx.addIssue({
      code: 'custom',
      path: ['maintenanceMessage'],
      message: 'Required when force-disabling.'
    })
  }
})

type Form = z.output<typeof schema>

const state = reactive<Partial<Form>>({})
const submitting = ref(false)
const errorMessage = ref<string | null>(null)

function reset() {
  state.state = props.editing?.state ?? 'Default'
  state.maintenanceMessage = props.editing?.maintenanceMessage ?? ''
  errorMessage.value = null
}

watch(open, (value) => {
  if (value) reset()
})

// When transitioning away from ForceDisabled, blank the message so the form
// matches the wire payload the server will accept.
watch(() => state.state, (next, prev) => {
  if (prev === 'ForceDisabled' && next !== 'ForceDisabled') {
    state.maintenanceMessage = ''
  }
})

async function onSubmit(event: FormSubmitEvent<Form>) {
  submitting.value = true
  errorMessage.value = null
  try {
    const message = event.data.state === 'ForceDisabled'
      ? event.data.maintenanceMessage.trim()
      : null
    await props.onSubmitForm({
      state: event.data.state as FeatureOverrideState,
      maintenanceMessage: message
    })
    open.value = false
  } catch (err: unknown) {
    const status = (err as { statusCode?: number, response?: { status?: number } })?.statusCode
      ?? (err as { response?: { status?: number } })?.response?.status
    const name = (err as { name?: string })?.name
    if (name === 'MissingMaintenanceMessageError') {
      errorMessage.value = 'A maintenance message is required when force-disabling.'
    } else if (name === 'StaleMaintenanceMessageError') {
      errorMessage.value = 'Clear the maintenance message before changing state.'
    } else if (status === 422) {
      errorMessage.value = 'Server rejected the change — check the maintenance message field.'
    } else if (status === 403) {
      errorMessage.value = 'You don\'t have permission to change feature overrides.'
    } else if (status === 404) {
      errorMessage.value = 'This feature is no longer registered. Refresh the page.'
    } else {
      errorMessage.value = 'Unable to save. Please try again.'
    }
  } finally {
    submitting.value = false
  }
}

const stateOptions = FEATURE_OVERRIDE_STATES.map(s => ({
  value: s.value,
  label: s.label
}))
</script>

<template>
  <UModal
    v-model:open="open"
    :title="editing ? `Edit ${editing.featureCode}` : 'Edit feature override'"
    description="Overrides apply to every school regardless of subscription tier."
  >
    <template #body>
      <UForm
        :schema="schema"
        :state="state"
        class="flex flex-col gap-4"
        @submit="onSubmit"
      >
        <UFormField label="Feature">
          <code class="block font-mono text-xs px-3 py-2 bg-elevated/40 rounded">
            {{ editing?.featureCode }}
          </code>
        </UFormField>

        <UFormField label="State" name="state" required>
          <URadioGroup
            v-model="state.state"
            :items="stateOptions"
            :disabled="submitting"
          />
          <template #help>
            <p class="text-xs text-muted">
              {{ FEATURE_OVERRIDE_STATES.find(s => s.value === state.state)?.description }}
            </p>
          </template>
        </UFormField>

        <UFormField
          v-if="state.state === 'ForceDisabled'"
          label="Maintenance message"
          name="maintenanceMessage"
          required
          hint="Shown to users in the 503 response body."
        >
          <UTextarea
            v-model="state.maintenanceMessage"
            :rows="3"
            class="w-full"
            placeholder="e.g. WhatsApp provider outage — ETA 30 min"
            :maxlength="500"
            :disabled="submitting"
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
            :loading="submitting"
            label="Save"
          />
        </div>
      </UForm>
    </template>
  </UModal>
</template>
