<script setup lang="ts">
import * as z from 'zod'
import type { FormSubmitEvent } from '@nuxt/ui'
import type { SuspendSchoolInput } from '~/features/platform-schools/application/ports'

const props = defineProps<{
  schoolName: string
  onSuspend: (input: SuspendSchoolInput) => Promise<unknown>
}>()

const open = defineModel<boolean>('open', { default: false })

const toast = useToast()

const schema = z.object({
  reason: z.string().trim().min(1, 'A reason is required')
})

type Form = z.output<typeof schema>

const state = reactive<Partial<Form>>({ reason: '' })
const submitting = ref(false)
const errorMessage = ref<string | null>(null)

watch(open, (value) => {
  if (value) {
    state.reason = ''
    errorMessage.value = null
  }
})

async function onSubmit(event: FormSubmitEvent<Form>) {
  submitting.value = true
  errorMessage.value = null
  try {
    await props.onSuspend({ reason: event.data.reason })
    toast.add({
      title: `${props.schoolName} suspended`,
      color: 'success',
      icon: 'i-lucide-check-circle'
    })
    open.value = false
  } catch (err: unknown) {
    const status = (err as { statusCode?: number, response?: { status?: number } })?.statusCode
      ?? (err as { response?: { status?: number } })?.response?.status
    if (status === 404) {
      errorMessage.value = 'School not found. It may have been removed.'
    } else if (status === 409) {
      errorMessage.value = 'School is not in a state that can be suspended.'
    } else if (status === 403) {
      errorMessage.value = 'You don\'t have permission to suspend schools.'
    } else {
      errorMessage.value = 'Unable to suspend this school. Please try again.'
    }
  } finally {
    submitting.value = false
  }
}
</script>

<template>
  <UModal
    v-model:open="open"
    title="Suspend school"
    :description="`This will block all school users from signing in to ${schoolName}. The action is audit-logged.`"
  >
    <template #body>
      <UForm
        :schema="schema"
        :state="state"
        class="flex flex-col gap-4"
        @submit="onSubmit"
      >
        <UFormField
          label="Reason"
          name="reason"
          required
          hint="This shows up in the audit log and helps explain the action later."
        >
          <UTextarea
            v-model="state.reason"
            :rows="3"
            class="w-full"
            placeholder="e.g. Non-payment for May 2026 invoice"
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
            color="error"
            :loading="submitting"
            label="Suspend"
          />
        </div>
      </UForm>
    </template>
  </UModal>
</template>
