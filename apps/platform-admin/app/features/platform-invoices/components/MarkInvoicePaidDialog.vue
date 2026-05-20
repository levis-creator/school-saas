<script setup lang="ts">
import * as z from 'zod'
import type { FormSubmitEvent } from '@nuxt/ui'
import type { MarkInvoicePaidInput } from '~/features/platform-invoices/domain/types'

const props = defineProps<{
  invoiceLabel: string
  onConfirm: (input: MarkInvoicePaidInput) => Promise<unknown>
}>()

const open = defineModel<boolean>('open', { default: false })

const toast = useToast()

const schema = z.object({
  reason: z.string().trim().min(1, 'A reason is required'),
  reference: z.string().trim().max(100).optional()
})

type Form = z.output<typeof schema>

const state = reactive<Partial<Form>>({ reason: '', reference: '' })
const submitting = ref(false)
const errorMessage = ref<string | null>(null)

watch(open, (value) => {
  if (value) {
    state.reason = ''
    state.reference = ''
    errorMessage.value = null
  }
})

async function onSubmit(event: FormSubmitEvent<Form>) {
  submitting.value = true
  errorMessage.value = null
  try {
    await props.onConfirm({
      reason: event.data.reason,
      reference: event.data.reference || null
    })
    toast.add({
      title: 'Invoice marked paid',
      color: 'success',
      icon: 'i-lucide-check-circle'
    })
    open.value = false
  } catch (err: unknown) {
    const status = (err as { statusCode?: number, response?: { status?: number } })?.statusCode
      ?? (err as { response?: { status?: number } })?.response?.status
    if (status === 404) {
      errorMessage.value = 'Invoice not found. It may have been removed.'
    } else if (status === 400) {
      errorMessage.value = 'Invoice cannot be marked paid in its current state.'
    } else if (status === 403) {
      errorMessage.value = 'You don\'t have permission to mark invoices paid.'
    } else {
      errorMessage.value = 'Unable to mark this invoice paid. Please try again.'
    }
  } finally {
    submitting.value = false
  }
}
</script>

<template>
  <UModal
    v-model:open="open"
    title="Mark invoice paid"
    :description="`Record a manual payment for ${invoiceLabel}. The action is audit-logged.`"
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
          hint="Why is this being marked paid manually? Shown in the audit log."
        >
          <UTextarea
            v-model="state.reason"
            :rows="3"
            class="w-full"
            placeholder="e.g. Bank transfer confirmed by finance team"
            :disabled="submitting"
          />
        </UFormField>

        <UFormField
          label="Reference (optional)"
          name="reference"
          hint="M-Pesa receipt, bank ref, or other payment ID."
        >
          <UInput
            v-model="state.reference"
            placeholder="e.g. BT-12345"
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
            color="primary"
            :loading="submitting"
            label="Mark paid"
          />
        </div>
      </UForm>
    </template>
  </UModal>
</template>
