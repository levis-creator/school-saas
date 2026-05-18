<script setup lang="ts">
import * as z from 'zod'
import type { FormSubmitEvent } from '@nuxt/ui'

// Generic reason-required confirm dialog. Used by Suspend and Cancel — the
// only thing that differs between the two is copy + button color, so a
// single component avoids duplicating the form + error-mapping boilerplate.
const props = defineProps<{
  title: string
  description: string
  confirmLabel: string
  confirmColor?: 'error' | 'warning' | 'primary'
  successMessage: string
  onConfirm: (reason: string) => Promise<unknown>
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
    await props.onConfirm(event.data.reason)
    toast.add({
      title: props.successMessage,
      color: 'success',
      icon: 'i-lucide-check-circle'
    })
    open.value = false
  } catch (err: unknown) {
    const status = (err as { statusCode?: number, response?: { status?: number } })?.statusCode
      ?? (err as { response?: { status?: number } })?.response?.status
    if (status === 404) {
      errorMessage.value = 'Subscription not found.'
    } else if (status === 400) {
      errorMessage.value = 'Invalid transition for this subscription\'s current state.'
    } else if (status === 403) {
      errorMessage.value = 'You don\'t have permission to perform this action.'
    } else {
      errorMessage.value = 'Action failed. Please try again.'
    }
  } finally {
    submitting.value = false
  }
}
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
        <UFormField
          label="Reason"
          name="reason"
          required
          hint="Shown in the audit log."
        >
          <UTextarea
            v-model="state.reason"
            :rows="3"
            class="w-full"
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
            :color="confirmColor ?? 'error'"
            :loading="submitting"
            :label="confirmLabel"
          />
        </div>
      </UForm>
    </template>
  </UModal>
</template>
