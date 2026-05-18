<script setup lang="ts">
import * as z from 'zod'
import type { FormSubmitEvent } from '@nuxt/ui'
import { PLATFORM_ROLES, type PlatformRoleSlug } from '~/features/platform-users/domain/types'
import type { CreatePlatformUserInput } from '~/features/platform-users/application/ports'

const props = defineProps<{
  onCreate: (input: CreatePlatformUserInput) => Promise<unknown>
}>()

const open = defineModel<boolean>('open', { default: false })

const toast = useToast()

const allowedSlugs = PLATFORM_ROLES.map(r => r.slug) as [PlatformRoleSlug, ...PlatformRoleSlug[]]

const schema = z.object({
  email: z.string().email('Enter a valid email'),
  firstName: z.string().min(1, 'First name is required'),
  lastName: z.string().min(1, 'Last name is required'),
  roleSlug: z.enum(allowedSlugs),
  password: z.string().min(12, 'At least 12 characters')
})

type Form = z.output<typeof schema>

const state = reactive<Partial<Form>>({
  email: '',
  firstName: '',
  lastName: '',
  roleSlug: 'support_agent',
  password: ''
})

const submitting = ref(false)
const errorMessage = ref<string | null>(null)

const roleOptions = PLATFORM_ROLES.map(r => ({ label: r.label, value: r.slug }))

function reset() {
  state.email = ''
  state.firstName = ''
  state.lastName = ''
  state.roleSlug = 'support_agent'
  state.password = ''
  errorMessage.value = null
}

watch(open, (value) => {
  if (value) reset()
})

async function onSubmit(event: FormSubmitEvent<Form>) {
  submitting.value = true
  errorMessage.value = null
  try {
    await props.onCreate(event.data)
    toast.add({ title: 'Operator created', color: 'success', icon: 'i-lucide-check-circle' })
    open.value = false
  } catch (err: unknown) {
    const status = (err as { statusCode?: number, response?: { status?: number } })?.statusCode
      ?? (err as { response?: { status?: number } })?.response?.status
    if (status === 409) {
      errorMessage.value = 'A platform user with that email already exists.'
    } else if (status === 400) {
      errorMessage.value = 'Validation failed. Check the form fields.'
    } else if (status === 403) {
      errorMessage.value = 'Only super_admin can create platform operators.'
    } else {
      errorMessage.value = 'Unable to create operator. Please try again.'
    }
  } finally {
    submitting.value = false
  }
}
</script>

<template>
  <UModal v-model:open="open" title="New platform operator" description="Create an internal admin operator">
    <template #body>
      <UForm
        :schema="schema"
        :state="state"
        class="flex flex-col gap-4"
        @submit="onSubmit"
      >
        <UFormField label="Email" name="email" required>
          <UInput
            v-model="state.email"
            type="email"
            autocomplete="email"
            class="w-full"
            :disabled="submitting"
          />
        </UFormField>

        <div class="grid grid-cols-2 gap-3">
          <UFormField label="First name" name="firstName" required>
            <UInput v-model="state.firstName" class="w-full" :disabled="submitting" />
          </UFormField>
          <UFormField label="Last name" name="lastName" required>
            <UInput v-model="state.lastName" class="w-full" :disabled="submitting" />
          </UFormField>
        </div>

        <UFormField label="Role" name="roleSlug" required>
          <USelect
            v-model="state.roleSlug"
            :items="roleOptions"
            class="w-full"
            :disabled="submitting"
          />
        </UFormField>

        <UFormField
          label="Password"
          name="password"
          required
          hint="Minimum 12 characters. Share securely with the new operator."
        >
          <UInput
            v-model="state.password"
            type="password"
            autocomplete="new-password"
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
          <UButton type="submit" :loading="submitting" label="Create operator" />
        </div>
      </UForm>
    </template>
  </UModal>
</template>
