<script setup lang="ts">
import * as z from 'zod'
import type { FormSubmitEvent } from '@nuxt/ui'

const props = defineProps<{
  schoolName: string
  subdomain: string
  // Sensible defaults: caller can omit if they don't know which school user
  // to impersonate yet. The dialog asks for it.
  defaultUserId?: string
  onConfirm: (input: { userId: string, reason: string }) => Promise<unknown>
}>()

const open = defineModel<boolean>('open', { default: false })

const toast = useToast()

const schema = z.object({
  userId: z.string().trim().min(1, 'Pick a school user to impersonate'),
  reason: z.string().trim().min(1, 'A reason is required')
})

type Form = z.output<typeof schema>

const state = reactive<Partial<Form>>({ userId: '', reason: '' })
const submitting = ref(false)
const errorMessage = ref<string | null>(null)

watch(open, (value) => {
  if (value) {
    state.userId = props.defaultUserId ?? ''
    state.reason = ''
    errorMessage.value = null
  }
})

async function onSubmit(event: FormSubmitEvent<Form>) {
  submitting.value = true
  errorMessage.value = null
  try {
    await props.onConfirm({
      userId: event.data.userId.trim(),
      reason: event.data.reason
    })
    // We never reach this on the happy path — the parent navigates the window
    // away. But if it doesn't (e.g. SSR test env), close the dialog cleanly.
    open.value = false
  } catch (err: unknown) {
    const status = (err as { statusCode?: number, response?: { status?: number } })?.statusCode
      ?? (err as { response?: { status?: number } })?.response?.status
    if (status === 403) {
      errorMessage.value = 'You don\'t have permission to impersonate users.'
    } else if (status === 404) {
      errorMessage.value = 'School or user not found.'
    } else if (status === 409) {
      errorMessage.value = 'Cannot impersonate this user (membership inactive or self-impersonation).'
    } else {
      errorMessage.value = 'Unable to start impersonation. Please try again.'
    }
    toast.add({
      title: 'Impersonation failed',
      description: errorMessage.value,
      color: 'error',
      icon: 'i-lucide-circle-alert'
    })
  } finally {
    submitting.value = false
  }
}
</script>

<template>
  <UModal
    v-model:open="open"
    title="Impersonate a school user"
    :description="`You're about to enter ${schoolName} as one of its users. This is audit-logged and the school owner is notified.`"
  >
    <template #body>
      <UForm
        :schema="schema"
        :state="state"
        class="flex flex-col gap-4"
        @submit="onSubmit"
      >
        <UAlert
          color="warning"
          variant="soft"
          icon="i-lucide-shield-alert"
          title="What happens next"
          description="A 15-minute, non-refreshable session token is issued. You'll be redirected to the school subdomain and every action you take is recorded against your platform user ID."
        />

        <UFormField
          label="School user ID"
          name="userId"
          required
          hint="The UUID of the school user to impersonate. Look this up from the school's members list."
        >
          <UInput
            v-model="state.userId"
            class="w-full font-mono text-xs"
            placeholder="00000000-0000-0000-0000-000000000000"
            :disabled="submitting"
          />
        </UFormField>

        <UFormField
          label="Reason"
          name="reason"
          required
          hint="Why are you entering this account? Shows up in the audit log."
        >
          <UTextarea
            v-model="state.reason"
            :rows="3"
            class="w-full"
            placeholder="e.g. Investigating support ticket #4821 — parent can't see report card"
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
            color="warning"
            :loading="submitting"
            :label="`Enter ${subdomain}.soma.co.ke`"
          />
        </div>
      </UForm>
    </template>
  </UModal>
</template>
