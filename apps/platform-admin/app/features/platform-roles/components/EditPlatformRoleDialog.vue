<script setup lang="ts">
import * as z from 'zod'
import type { FormSubmitEvent } from '@nuxt/ui'
import type { PlatformRole, UpdatePlatformRoleInput } from '~/features/platform-roles/domain/types'

const props = defineProps<{
  role: PlatformRole | null
  onSave: (roleId: string, input: UpdatePlatformRoleInput) => Promise<unknown>
}>()

const open = defineModel<boolean>('open', { default: false })

const toast = useToast()

const schema = z.object({
  name: z.string().min(1, 'Name is required').max(120),
  description: z.string().max(500).optional()
})

type Form = z.output<typeof schema>

const state = reactive<Partial<Form>>({
  name: '',
  description: ''
})

const submitting = ref(false)
const errorMessage = ref<string | null>(null)

watch(() => [open.value, props.role] as const, ([isOpen, role]) => {
  if (isOpen && role) {
    state.name = role.name
    state.description = role.description ?? ''
    errorMessage.value = null
  }
})

async function onSubmit(event: FormSubmitEvent<Form>) {
  if (!props.role) return
  submitting.value = true
  errorMessage.value = null
  try {
    await props.onSave(props.role.id, {
      name: event.data.name,
      description: event.data.description?.trim() || null
    })
    toast.add({ title: 'Role updated', color: 'success', icon: 'i-lucide-check-circle' })
    open.value = false
  } catch (err: unknown) {
    const status = (err as { statusCode?: number, response?: { status?: number } })?.statusCode
      ?? (err as { response?: { status?: number } })?.response?.status
    errorMessage.value = status === 409
      ? 'System roles cannot be renamed.'
      : status === 400
        ? 'Validation failed.'
        : status === 403
          ? 'You don\'t have permission to edit roles.'
          : 'Failed to save. Please try again.'
  } finally {
    submitting.value = false
  }
}
</script>

<template>
  <UModal
    v-model:open="open"
    :title="role ? `Edit role — ${role.name}` : 'Edit role'"
    description="Update the role's name and description. Permissions are edited on the card."
  >
    <template #body>
      <UForm
        :schema="schema"
        :state="state"
        class="flex flex-col gap-4"
        @submit="onSubmit"
      >
        <UFormField label="Name" name="name" required>
          <UInput
            v-model="state.name"
            class="w-full"
            :disabled="submitting"
          />
        </UFormField>

        <UFormField label="Description" name="description">
          <UInput
            v-model="state.description"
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
          <UButton type="submit" :loading="submitting" label="Save changes" />
        </div>
      </UForm>
    </template>
  </UModal>
</template>
