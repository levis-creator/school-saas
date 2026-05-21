<script setup lang="ts">
import * as z from 'zod'
import type { Guardian } from '~/features/students/domain/guardian'

const props = defineProps<{
  studentId: string
  mode: 'create' | 'edit'
  guardian?: Guardian | null
}>()

const open = defineModel<boolean>('open', { default: false })
const emit = defineEmits<{ saved: [] }>()

const { create, update } = useGuardianMutations()
const toast = useToast()

const isCreate = computed(() => props.mode === 'create')

// Phone shape mirrors the backend validator (^\+?[0-9][0-9\s-]{6,19}$).
const phoneRule = /^\+?[0-9][0-9\s-]{6,19}$/
const emailRule = /^[^@\s]+@[^@\s]+\.[^@\s]+$/

const schema = z.object({
  firstName: z.string().trim().min(1, 'First name is required').max(100, 'Too long'),
  lastName: z.string().trim().min(1, 'Last name is required').max(100, 'Too long'),
  phone: z.string().trim().regex(phoneRule, 'Enter a valid phone number'),
  email: z.string().trim().max(320, 'Too long').refine(v => !v || emailRule.test(v), 'Enter a valid email'),
  relationship: z.string().trim().max(50, 'Too long'),
  isPrimaryContact: z.boolean()
})

const state = reactive({
  firstName: props.guardian?.firstName ?? '',
  lastName: props.guardian?.lastName ?? '',
  phone: props.guardian?.phone ?? '',
  email: props.guardian?.email ?? '',
  relationship: props.guardian?.relationship ?? '',
  isPrimaryContact: props.guardian?.isPrimaryContact ?? false
})

const submitting = ref(false)
const errorMessage = ref<string | null>(null)

function resetFromProps() {
  state.firstName = props.guardian?.firstName ?? ''
  state.lastName = props.guardian?.lastName ?? ''
  state.phone = props.guardian?.phone ?? ''
  state.email = props.guardian?.email ?? ''
  state.relationship = props.guardian?.relationship ?? ''
  state.isPrimaryContact = props.guardian?.isPrimaryContact ?? false
  errorMessage.value = null
}

watch(open, (value) => {
  if (value) resetFromProps()
})

async function onSubmit() {
  submitting.value = true
  errorMessage.value = null
  const payload = {
    firstName: state.firstName,
    lastName: state.lastName,
    phone: state.phone,
    email: state.email,
    relationship: state.relationship,
    isPrimaryContact: state.isPrimaryContact
  }
  try {
    if (isCreate.value) {
      await create(props.studentId, payload)
    } else if (props.guardian) {
      await update(props.studentId, props.guardian.id, { ...payload, xmin: props.guardian.xmin })
    }
    toast.add({
      title: isCreate.value ? 'Guardian added' : 'Guardian updated',
      color: 'success',
      icon: 'i-lucide-check-circle'
    })
    open.value = false
    emit('saved')
  } catch (err: unknown) {
    const data = (err as { data?: { detail?: string } })?.data
    errorMessage.value = data?.detail ?? 'Could not save the guardian. Please try again.'
  } finally {
    submitting.value = false
  }
}
</script>

<template>
  <UModal
    v-model:open="open"
    :title="isCreate ? 'Add guardian' : 'Edit guardian'"
  >
    <template #body>
      <UForm
        :schema="schema"
        :state="state"
        class="flex flex-col gap-4"
        @submit="onSubmit"
      >
        <div class="grid grid-cols-1 sm:grid-cols-2 gap-4">
          <UFormField label="First name" name="firstName" required>
            <UInput v-model="state.firstName" class="w-full" :disabled="submitting" />
          </UFormField>
          <UFormField label="Last name" name="lastName" required>
            <UInput v-model="state.lastName" class="w-full" :disabled="submitting" />
          </UFormField>
        </div>

        <UFormField label="Phone" name="phone" required>
          <UInput
            v-model="state.phone"
            placeholder="+254700000000"
            class="w-full"
            :disabled="submitting"
          />
        </UFormField>

        <UFormField label="Email" name="email" hint="Optional">
          <UInput
            v-model="state.email"
            type="email"
            class="w-full"
            :disabled="submitting"
          />
        </UFormField>

        <UFormField label="Relationship" name="relationship" hint="Optional">
          <UInput
            v-model="state.relationship"
            placeholder="Mother, Father, Guardian…"
            class="w-full"
            :disabled="submitting"
          />
        </UFormField>

        <UFormField name="isPrimaryContact">
          <UCheckbox v-model="state.isPrimaryContact" label="Primary contact" :disabled="submitting" />
        </UFormField>

        <UAlert
          v-if="errorMessage"
          color="error"
          variant="soft"
          :title="errorMessage"
          icon="i-lucide-circle-alert"
        />

        <div class="flex justify-end gap-2">
          <UButton
            color="neutral"
            variant="ghost"
            :disabled="submitting"
            @click="open = false"
          >
            Cancel
          </UButton>
          <UButton type="submit" color="primary" :loading="submitting">
            {{ isCreate ? 'Add guardian' : 'Save changes' }}
          </UButton>
        </div>
      </UForm>
    </template>
  </UModal>
</template>
