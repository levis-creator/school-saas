<script setup lang="ts">
import { computed, reactive, ref, watch } from 'vue'
import { useCreateSchool } from '~/features/platform-schools/composables/useCreateSchool'
import { usePlatformTiers } from '~/features/platform-tiers/composables/usePlatformTiers'
import {
  CreateSchoolConflictError,
  CreateSchoolValidationError
} from '~/features/platform-schools/domain/errors'
import type { CreateSchoolResponse } from '~/features/platform-schools/domain/types'

const emit = defineEmits<{
  (e: 'created', response: CreateSchoolResponse): void
}>()

interface WizardForm {
  subdomain: string
  schoolName: string
  brandPrimaryColor: string
  tierSlug: string
  ownerEmail: string
  ownerFirstName: string
  ownerLastName: string
  notes: string
}

const NOTES_MAX = 2048
const STEPS = [
  { key: 'identity', label: 'Identity', icon: 'i-lucide-globe' },
  { key: 'branding', label: 'Branding', icon: 'i-lucide-palette' },
  { key: 'tier', label: 'Tier', icon: 'i-lucide-layers' },
  { key: 'owner', label: 'Owner invite', icon: 'i-lucide-mail' }
] as const

const form = reactive<WizardForm>({
  subdomain: '',
  schoolName: '',
  brandPrimaryColor: '',
  tierSlug: 'starter',
  ownerEmail: '',
  ownerFirstName: '',
  ownerLastName: '',
  notes: ''
})

const stepIndex = ref(0)
const errorMessage = ref<string | null>(null)
const fieldError = ref<string | null>(null)

// Indexed access is `T | undefined` under noUncheckedIndexedAccess; we always
// clamp stepIndex so this is safe.
const currentStepKey = computed(() => STEPS[stepIndex.value]?.key ?? STEPS[0].key)

const {
  availability,
  checking,
  submitting,
  checkSubdomain,
  createSchool
} = useCreateSchool()

// Tiers source for step 3. `includeInactive: false` because operators must
// not be able to put a fresh school onto a deactivated plan.
const tierParams = ref({ includeInactive: false })
const { data: tiers, pending: tiersPending } = usePlatformTiers(tierParams)
const activeTiers = computed(() => (tiers.value ?? []).filter(t => t.isActive))

watch(() => form.subdomain, (value) => {
  // Reset stale availability the moment the input changes so the badge
  // doesn't claim the OLD value is available while a new check is debouncing.
  availability.value = null
  checkSubdomain(value)
})

// Clear a stale submit error when the operator changes step or edits any
// field. Done in a watcher (not inside the canAdvance computed) so the
// computed stays side-effect free.
watch([stepIndex, form], () => {
  errorMessage.value = null
})

const canAdvance = computed(() => {
  switch (currentStepKey.value) {
    case 'identity':
      return Boolean(form.subdomain.trim() && form.schoolName.trim() && availability.value?.available)
    case 'branding':
      return true
    case 'tier':
      return Boolean(form.tierSlug)
    case 'owner':
      return Boolean(form.ownerEmail.trim() && form.ownerFirstName.trim() && form.ownerLastName.trim())
  }
  return false
})

const notesByteCount = computed(() => new TextEncoder().encode(form.notes).byteLength)

function nextStep() {
  if (stepIndex.value < STEPS.length - 1) {
    stepIndex.value += 1
  }
}

function prevStep() {
  if (stepIndex.value > 0) {
    stepIndex.value -= 1
  }
}

async function submit() {
  fieldError.value = null
  errorMessage.value = null
  try {
    const response = await createSchool({
      subdomain: form.subdomain,
      schoolName: form.schoolName,
      tierSlug: form.tierSlug,
      ownerEmail: form.ownerEmail,
      ownerFirstName: form.ownerFirstName,
      ownerLastName: form.ownerLastName,
      brandPrimaryColor: form.brandPrimaryColor || null,
      notes: form.notes || null
    })
    emit('created', response)
  } catch (err: unknown) {
    if (err instanceof CreateSchoolValidationError) {
      fieldError.value = err.field
      errorMessage.value = err.message
      stepIndex.value = stepForField(err.field)
      return
    }
    if (err instanceof CreateSchoolConflictError) {
      fieldError.value = err.field
      errorMessage.value = err.message
      stepIndex.value = err.field === 'subdomain' ? 0 : 3
      return
    }
    const status = (err as { status?: number, statusCode?: number }).status
      ?? (err as { statusCode?: number }).statusCode
    if (status === 403) {
      errorMessage.value = 'You don\'t have permission to create schools.'
    } else if (status === 400) {
      errorMessage.value = (err as { data?: { detail?: string } }).data?.detail
        ?? 'The request was rejected. Check the fields and try again.'
    } else {
      errorMessage.value = 'Something went wrong while creating the school. Please try again.'
    }
  }
}

function stepForField(field: string): number {
  if (field === 'subdomain' || field === 'schoolName') return 0
  if (field === 'brandPrimaryColor') return 1
  if (field === 'tierSlug') return 2
  return 3
}
</script>

<template>
  <UCard>
    <template #header>
      <ol class="flex items-center gap-3">
        <li
          v-for="(step, index) in STEPS"
          :key="step.key"
          class="flex items-center gap-2 text-sm"
          :class="index === stepIndex ? 'text-primary font-semibold' : 'text-muted'"
        >
          <UIcon
            :name="index < stepIndex ? 'i-lucide-check-circle' : step.icon"
            :class="index < stepIndex ? 'text-success' : ''"
          />
          {{ step.label }}
          <UIcon v-if="index < STEPS.length - 1" name="i-lucide-chevron-right" class="text-muted" />
        </li>
      </ol>
    </template>

    <section class="flex flex-col gap-4">
      <!-- Step 1: Identity -->
      <template v-if="currentStepKey === 'identity'">
        <UFormField
          label="Subdomain"
          name="subdomain"
          required
          hint="Lowercase letters, digits, and hyphens. Schools live at https://[subdomain].soma.co.ke."
        >
          <div class="flex items-center gap-2">
            <UInput
              v-model="form.subdomain"
              placeholder="acme-academy"
              class="flex-1"
              autocomplete="off"
            />
            <SubdomainAvailabilityBadge :availability="availability" :checking="checking" />
          </div>
        </UFormField>
        <UFormField label="School name" name="schoolName" required>
          <UInput v-model="form.schoolName" placeholder="Acme Academy" />
        </UFormField>
      </template>

      <!-- Step 2: Branding -->
      <template v-if="currentStepKey === 'branding'">
        <UFormField label="Brand primary color" name="brandPrimaryColor" hint="Hex value like #1e40af. Skip if the school will pick later.">
          <div class="flex items-center gap-2">
            <UInput v-model="form.brandPrimaryColor" placeholder="#1e40af" class="w-40" />
            <span
              v-if="/^#[0-9a-fA-F]{6}$/.test(form.brandPrimaryColor)"
              class="inline-block size-8 rounded border border-default"
              :style="{ backgroundColor: form.brandPrimaryColor }"
            />
          </div>
        </UFormField>
      </template>

      <!-- Step 3: Tier -->
      <template v-if="currentStepKey === 'tier'">
        <AppLoading v-if="tiersPending" />
        <URadioGroup
          v-else
          v-model="form.tierSlug"
          :items="activeTiers.map(t => ({
            value: t.slug,
            label: t.name,
            description: `KES ${t.monthlyPriceKes.toLocaleString('en-KE')} / month · up to ${t.maxStudents ?? 'unlimited'} students`
          }))"
        />
      </template>

      <!-- Step 4: Owner invite -->
      <template v-if="currentStepKey === 'owner'">
        <UFormField label="Owner email" name="ownerEmail" required>
          <UInput v-model="form.ownerEmail" type="email" placeholder="head@acme.co.ke" />
        </UFormField>
        <div class="grid grid-cols-2 gap-3">
          <UFormField label="First name" name="ownerFirstName" required>
            <UInput v-model="form.ownerFirstName" />
          </UFormField>
          <UFormField label="Last name" name="ownerLastName" required>
            <UInput v-model="form.ownerLastName" />
          </UFormField>
        </div>
        <UFormField
          label="Notes"
          name="notes"
          :hint="`Audited with the create action. ${notesByteCount} / ${NOTES_MAX} bytes.`"
        >
          <UTextarea v-model="form.notes" :rows="3" placeholder="e.g. Sales call 2026-05-12, agreed Pro tier from Aug." />
        </UFormField>
      </template>

      <UAlert
        v-if="errorMessage"
        color="error"
        variant="soft"
        :title="errorMessage"
        icon="i-lucide-circle-alert"
      />
    </section>

    <template #footer>
      <div class="flex items-center justify-between">
        <UButton
          color="neutral"
          variant="ghost"
          :disabled="stepIndex === 0 || submitting"
          icon="i-lucide-chevron-left"
          @click="prevStep"
        >
          Back
        </UButton>
        <UButton
          v-if="stepIndex < STEPS.length - 1"
          color="primary"
          :disabled="!canAdvance"
          icon="i-lucide-chevron-right"
          trailing
          @click="nextStep"
        >
          Next
        </UButton>
        <UButton
          v-else
          color="primary"
          :loading="submitting"
          :disabled="!canAdvance"
          icon="i-lucide-check"
          @click="submit"
        >
          Create school
        </UButton>
      </div>
    </template>
  </UCard>
</template>
