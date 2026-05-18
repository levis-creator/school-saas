<script setup lang="ts">
import * as z from 'zod'
import type { FormSubmitEvent } from '@nuxt/ui'
import type { Announcement } from '~/features/platform-announcements/domain/types'
import { ANNOUNCEMENT_AUDIENCES, ANNOUNCEMENT_SEVERITIES } from '~/features/platform-announcements/domain/types'
import type { AnnouncementInput } from '~/features/platform-announcements/application/ports'

const props = defineProps<{
  // Null = create mode. Set = edit mode (form pre-fills).
  editing: Announcement | null
  onSubmitForm: (input: AnnouncementInput) => Promise<unknown>
}>()

const open = defineModel<boolean>('open', { default: false })

const toast = useToast()

const schema = z.object({
  severity: z.enum(['Info', 'Warning', 'Error']),
  audience: z.enum(['All', 'Schools', 'Admins']),
  message: z.string().trim().min(1, 'Message is required').max(500, 'Max 500 characters'),
  // datetime-local inputs return 'YYYY-MM-DDTHH:mm' without timezone.
  // We re-attach the local-zone offset on submit by going through new Date().
  // endsAt uses empty string as the "not set" sentinel because UInput's
  // v-model only accepts string | undefined — null trips a TS error.
  startsAt: z.string().min(1, 'Start time is required'),
  endsAt: z.string(),
  isActive: z.boolean()
})

type Form = z.output<typeof schema>

function toLocalInputValue(iso: string | null): string {
  if (!iso) return ''
  try {
    const d = new Date(iso)
    const pad = (n: number) => n.toString().padStart(2, '0')
    return `${d.getFullYear()}-${pad(d.getMonth() + 1)}-${pad(d.getDate())}T${pad(d.getHours())}:${pad(d.getMinutes())}`
  } catch {
    return ''
  }
}

function nowAsLocalInputValue(): string {
  return toLocalInputValue(new Date().toISOString())
}

const state = reactive<Partial<Form>>({})
const submitting = ref(false)
const errorMessage = ref<string | null>(null)

function reset() {
  if (props.editing) {
    state.severity = props.editing.severity
    state.audience = props.editing.audience
    state.message = props.editing.message
    state.startsAt = toLocalInputValue(props.editing.startsAt)
    state.endsAt = toLocalInputValue(props.editing.endsAt)
    state.isActive = props.editing.isActive
  } else {
    state.severity = 'Info'
    state.audience = 'Schools'
    state.message = ''
    state.startsAt = nowAsLocalInputValue()
    state.endsAt = ''
    state.isActive = true
  }
  errorMessage.value = null
}

watch(open, (value) => {
  if (value) reset()
})

async function onSubmit(event: FormSubmitEvent<Form>) {
  submitting.value = true
  errorMessage.value = null
  try {
    const startsAtIso = new Date(event.data.startsAt).toISOString()
    const endsAtIso = event.data.endsAt.length > 0 ? new Date(event.data.endsAt).toISOString() : null
    await props.onSubmitForm({
      severity: event.data.severity,
      audience: event.data.audience,
      message: event.data.message,
      startsAt: startsAtIso,
      endsAt: endsAtIso,
      isActive: event.data.isActive
    })
    toast.add({
      title: props.editing ? 'Announcement updated' : 'Announcement created',
      color: 'success',
      icon: 'i-lucide-check-circle'
    })
    open.value = false
  } catch (err: unknown) {
    const status = (err as { statusCode?: number, response?: { status?: number } })?.statusCode
      ?? (err as { response?: { status?: number } })?.response?.status
    const name = (err as { name?: string })?.name
    if (name === 'MissingAnnouncementMessageError') {
      errorMessage.value = 'Message cannot be empty.'
    } else if (name === 'InvalidScheduleError') {
      errorMessage.value = 'End time must be after the start time.'
    } else if (status === 403) {
      errorMessage.value = 'You don\'t have permission to manage announcements.'
    } else if (status === 404) {
      errorMessage.value = 'Announcement was already deleted by someone else.'
    } else {
      errorMessage.value = 'Unable to save. Please try again.'
    }
  } finally {
    submitting.value = false
  }
}

const severityOptions = ANNOUNCEMENT_SEVERITIES.map(s => ({ label: s.label, value: s.value }))
const audienceOptions = ANNOUNCEMENT_AUDIENCES.map(a => ({ label: a.label, value: a.value }))
</script>

<template>
  <UModal
    v-model:open="open"
    :title="editing ? 'Edit announcement' : 'New announcement'"
    description="System announcements render at the top of every dashboard within the chosen audience."
  >
    <template #body>
      <UForm
        :schema="schema"
        :state="state"
        class="flex flex-col gap-4"
        @submit="onSubmit"
      >
        <div class="grid grid-cols-2 gap-3">
          <UFormField label="Severity" name="severity" required>
            <USelect
              v-model="state.severity"
              :items="severityOptions"
              class="w-full"
              :disabled="submitting"
            />
          </UFormField>
          <UFormField label="Audience" name="audience" required>
            <USelect
              v-model="state.audience"
              :items="audienceOptions"
              class="w-full"
              :disabled="submitting"
            />
          </UFormField>
        </div>

        <UFormField
          label="Message"
          name="message"
          required
          hint="Max 500 characters."
        >
          <UTextarea
            v-model="state.message"
            :rows="3"
            class="w-full"
            placeholder="e.g. M-Pesa STK push is currently degraded. Payments may take a few minutes to confirm."
            :disabled="submitting"
          />
        </UFormField>

        <div class="grid grid-cols-2 gap-3">
          <UFormField label="Starts at" name="startsAt" required>
            <UInput
              v-model="state.startsAt"
              type="datetime-local"
              class="w-full"
              :disabled="submitting"
            />
          </UFormField>
          <UFormField label="Ends at" name="endsAt" hint="Leave blank for indefinite.">
            <UInput
              v-model="state.endsAt"
              type="datetime-local"
              class="w-full"
              :disabled="submitting"
            />
          </UFormField>
        </div>

        <UFormField label="Status" name="isActive">
          <USwitch
            v-model="state.isActive"
            label="Published"
            :description="state.isActive ? 'Visible to its audience within the window.' : 'Saved as a draft, not displayed.'"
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
            :label="editing ? 'Save changes' : 'Create announcement'"
          />
        </div>
      </UForm>
    </template>
  </UModal>
</template>
