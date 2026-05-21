<script setup lang="ts">
import * as z from 'zod'
import {
  Gender,
  genderLabel,
  type ClassListItem,
  type Student
} from '~/features/students/domain/types'

// Shared create/edit form for a student's basic fields. The parent page owns
// the submit action (and its submitting/error state) and maps the emitted
// values onto the right gateway input — this component is purely the fields +
// client-side validation, mirroring the backend validators.
//
// In edit mode the admission number is shown read-only (it isn't in
// UpdateStudentDto) and the class picker is hidden (class moves via transfer).
interface Props {
  mode: 'create' | 'edit'
  classes: ClassListItem[]
  initial?: Student | null
  submitting?: boolean
  errorMessage?: string | null
  cancelTo: string
}

const props = defineProps<Props>()

export interface StudentFormValues {
  admissionNumber: string
  firstName: string
  middleName: string | null
  lastName: string
  dateOfBirth: string
  gender: Gender
  currentClassId: string | null
}

const emit = defineEmits<{ submit: [values: StudentFormValues] }>()

// Sentinel for "no class" — USelect (reka-ui) reserves the empty string for
// "cleared", so a real item can't use value="". Maps back to null on submit.
const NO_CLASS = 'none'

const todayStr = new Date().toISOString().slice(0, 10)
const minDobStr = new Date(new Date().setFullYear(new Date().getFullYear() - 100))
  .toISOString().slice(0, 10)

const isCreate = computed(() => props.mode === 'create')

// Backend rule: ^[A-Z0-9/\-]{3,50}$. Accept any case in the form (the use case
// upper-cases before sending) so operators aren't fighting the caps lock.
const admissionRule = /^[a-z0-9/-]{3,50}$/i
const validGenders = Object.values(Gender) as number[]

const baseShape = {
  firstName: z.string().trim().min(1, 'First name is required').max(100, 'Too long'),
  lastName: z.string().trim().min(1, 'Last name is required').max(100, 'Too long'),
  middleName: z.string().trim().max(100, 'Too long'),
  gender: z.number({ message: 'Select a gender' })
    .refine(v => validGenders.includes(v), 'Select a gender'),
  dateOfBirth: z.string().min(1, 'Date of birth is required')
    .refine((s) => {
      const d = new Date(s)
      return !Number.isNaN(d.getTime()) && s <= todayStr
    }, 'Date of birth cannot be in the future')
    .refine(s => s >= minDobStr, 'Date of birth is unreasonably old')
}

const schema = computed(() => isCreate.value
  ? z.object({
      ...baseShape,
      admissionNumber: z.string().trim()
        .regex(admissionRule, '3–50 letters, numbers, slash or hyphen')
    })
  : z.object(baseShape))

const state = reactive<{
  admissionNumber: string
  firstName: string
  middleName: string
  lastName: string
  dateOfBirth: string
  gender: Gender | undefined
  currentClassId: string
}>({
  admissionNumber: props.initial?.admissionNumber ?? '',
  firstName: props.initial?.firstName ?? '',
  middleName: props.initial?.middleName ?? '',
  lastName: props.initial?.lastName ?? '',
  dateOfBirth: props.initial?.dateOfBirth ?? '',
  gender: props.initial?.gender,
  currentClassId: props.initial?.currentClassId ?? NO_CLASS
})

const genderOptions = validGenders.map(v => ({ label: genderLabel(v as Gender), value: v }))
const classOptions = computed(() => [
  { label: 'No class', value: NO_CLASS },
  ...props.classes.map(c => ({ label: c.name, value: c.id }))
])

// UForm only fires @submit after the schema validates, so the cast to the
// resolved types here is safe (gender is guaranteed set, fields trimmed).
function onSubmit() {
  const middle = state.middleName.trim()
  emit('submit', {
    admissionNumber: state.admissionNumber,
    firstName: state.firstName,
    middleName: middle ? middle : null,
    lastName: state.lastName,
    dateOfBirth: state.dateOfBirth,
    gender: state.gender as Gender,
    currentClassId: state.currentClassId === NO_CLASS ? null : state.currentClassId
  })
}
</script>

<template>
  <UForm
    :schema="schema"
    :state="state"
    class="flex flex-col gap-4 max-w-xl"
    @submit="onSubmit"
  >
    <UFormField
      v-if="isCreate"
      label="Admission number"
      name="admissionNumber"
      required
    >
      <UInput
        v-model="state.admissionNumber"
        placeholder="ADM-001"
        class="w-full font-mono"
        :disabled="submitting"
      />
    </UFormField>
    <UFormField v-else label="Admission number">
      <UInput :model-value="state.admissionNumber" class="w-full font-mono" disabled />
    </UFormField>

    <div class="grid grid-cols-1 sm:grid-cols-2 gap-4">
      <UFormField label="First name" name="firstName" required>
        <UInput v-model="state.firstName" class="w-full" :disabled="submitting" />
      </UFormField>
      <UFormField label="Last name" name="lastName" required>
        <UInput v-model="state.lastName" class="w-full" :disabled="submitting" />
      </UFormField>
    </div>

    <UFormField label="Middle name" name="middleName" hint="Optional">
      <UInput v-model="state.middleName" class="w-full" :disabled="submitting" />
    </UFormField>

    <div class="grid grid-cols-1 sm:grid-cols-2 gap-4">
      <UFormField label="Date of birth" name="dateOfBirth" required>
        <UInput
          v-model="state.dateOfBirth"
          type="date"
          :max="todayStr"
          :min="minDobStr"
          class="w-full"
          :disabled="submitting"
        />
      </UFormField>
      <UFormField label="Gender" name="gender" required>
        <USelect
          v-model="state.gender"
          :items="genderOptions"
          placeholder="Select a gender"
          class="w-full"
          :disabled="submitting"
        />
      </UFormField>
    </div>

    <UFormField
      v-if="isCreate"
      label="Class"
      name="currentClassId"
      hint="Optional"
    >
      <USelect
        v-model="state.currentClassId"
        :items="classOptions"
        class="w-full"
        :disabled="submitting"
      />
    </UFormField>

    <UAlert
      v-if="errorMessage"
      color="error"
      variant="soft"
      icon="i-lucide-circle-alert"
      :title="errorMessage"
    />

    <div class="flex items-center gap-2">
      <UButton
        type="submit"
        :loading="submitting"
        :label="isCreate ? 'Create student' : 'Save changes'"
      />
      <UButton
        :to="cancelTo"
        label="Cancel"
        color="neutral"
        variant="ghost"
        :disabled="submitting"
      />
    </div>
  </UForm>
</template>
