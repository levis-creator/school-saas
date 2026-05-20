<script setup lang="ts">
import * as z from 'zod'
import type { FormSubmitEvent } from '@nuxt/ui'
import type { SchoolFeatureOverride } from '~/features/platform-school-feature-overrides/domain/types'
import type { UpsertSchoolFeatureOverrideInput } from '~/features/platform-school-feature-overrides/application/ports'

// Mode drives only copy + confirm colour. Both modes submit state=ForceDisabled
// with a non-empty maintenance message; re-enabling happens via the row switch.
type Mode = 'disable' | 'edit-message'

const props = defineProps<{
  editing: SchoolFeatureOverride | null
  mode: Mode
  onSubmitForm: (input: UpsertSchoolFeatureOverrideInput) => Promise<unknown>
}>()

const open = defineModel<boolean>('open', { default: false })

const schema = z.object({
  maintenanceMessage: z
    .string()
    .trim()
    .min(1, 'Required.')
    .max(500, 'Max 500 characters')
})

type Form = z.output<typeof schema>

const state = reactive<Partial<Form>>({})
const submitting = ref(false)
const errorMessage = ref<string | null>(null)

function reset() {
  state.maintenanceMessage = props.editing?.maintenanceMessage ?? ''
  errorMessage.value = null
}

watch(open, (value) => {
  if (value) reset()
})

async function onSubmit(event: FormSubmitEvent<Form>) {
  submitting.value = true
  errorMessage.value = null
  try {
    await props.onSubmitForm({
      state: 'ForceDisabled',
      maintenanceMessage: event.data.maintenanceMessage.trim()
    })
    open.value = false
  } catch (err: unknown) {
    const status = (err as { statusCode?: number, response?: { status?: number } })?.statusCode
      ?? (err as { response?: { status?: number } })?.response?.status
    const name = (err as { name?: string })?.name
    if (name === 'MissingMaintenanceMessageError') {
      errorMessage.value = 'A maintenance message is required.'
    } else if (status === 422) {
      errorMessage.value = 'Server rejected the change — check the maintenance message field.'
    } else if (status === 403) {
      errorMessage.value = 'You don\'t have permission to change feature overrides.'
    } else if (status === 404) {
      errorMessage.value = 'This feature or school is no longer available. Refresh the page.'
    } else {
      errorMessage.value = 'Unable to save. Please try again.'
    }
  } finally {
    submitting.value = false
  }
}

const title = computed(() => {
  const code = props.editing?.featureCode ?? ''
  return props.mode === 'disable'
    ? `Disable ${code} for this school`
    : `Edit maintenance message for ${code}`
})

const description = computed(() => props.mode === 'disable'
  ? 'This school will receive a 503 with the maintenance message. Other schools are unaffected.'
  : 'Update the message shown to this school\'s users while the feature is disabled.')

const confirmLabel = computed(() => props.mode === 'disable' ? 'Disable feature' : 'Save')
const confirmColor = computed<'error' | 'primary'>(() => props.mode === 'disable' ? 'error' : 'primary')
</script>

<template>
  <UModal
    v-model:open="open"
    :title="title"
    :description="description"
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

        <UFormField
          label="Maintenance message"
          name="maintenanceMessage"
          required
          hint="Shown to this school's users in the 503 response body."
        >
          <UTextarea
            v-model="state.maintenanceMessage"
            :rows="3"
            class="w-full"
            placeholder="e.g. Reports temporarily disabled pending data migration"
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
            :color="confirmColor"
            :label="confirmLabel"
          />
        </div>
      </UForm>
    </template>
  </UModal>
</template>
