<script setup lang="ts">
import * as z from 'zod'
import type { FormSubmitEvent } from '@nuxt/ui'
import type { PlatformTier, CreateTierInput, UpdateTierInput } from '~/features/platform-tiers/domain/types'
// Explicit import: composables added after the dev server started aren't picked
// up by Nuxt's auto-import scanner until it restarts, which would surface here
// as `Cannot read properties of undefined (reading 'value')` on the destructure.
import { useTierFeatureCatalog } from '~/features/platform-tiers/composables/useTierFeatureCatalog'

const props = defineProps<{
  // Null = create mode. Set = edit mode (form pre-fills, slug field locked).
  editing: PlatformTier | null
  onCreate: (input: CreateTierInput) => Promise<unknown>
  onUpdate: (id: string, input: UpdateTierInput) => Promise<unknown>
}>()

const open = defineModel<boolean>('open', { default: false })

const toast = useToast()
const { data: catalogData, pending: catalogPending } = useTierFeatureCatalog()
const catalog = computed(() => catalogData.value ?? [])
const catalogCodes = computed(() => new Set(catalog.value.map(e => e.code)))

// Slug rules mirror CreateTierDtoValidator on the backend: lowercase
// alphanumerics + hyphens, must start with a letter, 2–50 chars.
const SLUG_PATTERN = /^[a-z][a-z0-9-]{1,49}$/

const schema = z.object({
  slug: z.string()
    .trim()
    .min(2, 'Slug is required')
    .max(50, 'Max 50 characters')
    .regex(SLUG_PATTERN, 'Lowercase letters, digits, hyphens (start with a letter)'),
  name: z.string().trim().min(1, 'Name is required').max(120, 'Max 120 characters'),
  monthlyPriceKes: z.number().min(0, 'Must be ≥ 0').max(10_000_000, 'Too large'),
  sortOrder: z.number().int().min(0).max(1000),
  isActive: z.boolean(),
  // Caps mirror the backend validators: 1..1_000_000 students / 1..100_000
  // staff, OR unlimited (null).
  maxStudents: z.number().int().min(1, 'Must be ≥ 1').max(1_000_000, 'Too large').nullable(),
  maxStaff: z.number().int().min(1, 'Must be ≥ 1').max(100_000, 'Too large').nullable()
})

type Form = z.output<typeof schema>

const state = reactive<Partial<Form>>({})
// Features are tracked as a Set of codes the operator has switched on. On
// submit we union them with any preserved non-catalog (legacy) codes so we
// don't silently drop data that another tool or migration wrote.
const selectedFeatures = ref<Set<string>>(new Set())
// Catalog features the tier has on right now — drives the switch state.
function isFeatureOn(code: string): boolean {
  return selectedFeatures.value.has(code)
}
function toggleFeature(code: string, on: boolean) {
  const next = new Set(selectedFeatures.value)
  if (on) next.add(code)
  else next.delete(code)
  selectedFeatures.value = next
}

// Non-catalog values currently on the tier (legacy strings, hand-edited rows).
// Hidden from the switch list but preserved through save so a future deploy
// adding the corresponding SomaFeatures.* constant lights them up cleanly.
const preservedExtras = ref<string[]>([])

const submitting = ref(false)
const errorMessage = ref<string | null>(null)

// Unlimited <-> capped toggle. Computed v-models so the switch and number
// input stay in sync without manual watchers. Flipping to Unlimited nulls
// out the value; flipping back seeds a sensible default (matches backend
// validator min of 1).
const studentsUnlimited = computed<boolean>({
  get: () => state.maxStudents == null,
  set: (unlimited) => { state.maxStudents = unlimited ? null : 100 }
})
const staffUnlimited = computed<boolean>({
  get: () => state.maxStaff == null,
  set: (unlimited) => { state.maxStaff = unlimited ? null : 10 }
})

function reset() {
  if (props.editing) {
    state.slug = props.editing.slug
    state.name = props.editing.name
    state.monthlyPriceKes = props.editing.monthlyPriceKes
    state.sortOrder = props.editing.sortOrder
    state.isActive = props.editing.isActive
    state.maxStudents = props.editing.maxStudents
    state.maxStaff = props.editing.maxStaff
    selectedFeatures.value = new Set(
      props.editing.features.filter(code => catalogCodes.value.has(code))
    )
    preservedExtras.value = props.editing.features.filter(code => !catalogCodes.value.has(code))
  } else {
    state.slug = ''
    state.name = ''
    state.monthlyPriceKes = 0
    state.sortOrder = 0
    state.isActive = true
    // Default to unlimited on a fresh tier; the operator opts into a cap by
    // flipping the switch off, which surfaces the number input.
    state.maxStudents = null
    state.maxStaff = null
    selectedFeatures.value = new Set()
    preservedExtras.value = []
  }
  errorMessage.value = null
}

watch(open, (value) => {
  if (value) reset()
})

// If the catalog finishes loading after the dialog opens (cold cache), recompute
// the on/off split so legacy values don't briefly appear as catalog entries.
watch(catalogCodes, () => {
  if (open.value && props.editing) {
    selectedFeatures.value = new Set(
      props.editing.features.filter(code => catalogCodes.value.has(code))
    )
    preservedExtras.value = props.editing.features.filter(code => !catalogCodes.value.has(code))
  }
})

function buildFeatures(): string[] {
  // Keep order stable: catalog order first (matches the switch list), then any
  // preserved legacy codes appended in their original order.
  const out: string[] = []
  for (const entry of catalog.value) {
    if (selectedFeatures.value.has(entry.code)) out.push(entry.code)
  }
  for (const extra of preservedExtras.value) {
    if (!out.includes(extra)) out.push(extra)
  }
  return out
}

async function onSubmit(event: FormSubmitEvent<Form>) {
  submitting.value = true
  errorMessage.value = null
  try {
    const features = buildFeatures()
    if (props.editing) {
      await props.onUpdate(props.editing.id, {
        name: event.data.name,
        monthlyPriceKes: event.data.monthlyPriceKes,
        features,
        sortOrder: event.data.sortOrder,
        maxStudents: event.data.maxStudents,
        maxStaff: event.data.maxStaff
      })
    } else {
      await props.onCreate({
        slug: event.data.slug,
        name: event.data.name,
        monthlyPriceKes: event.data.monthlyPriceKes,
        features,
        sortOrder: event.data.sortOrder,
        isActive: event.data.isActive,
        maxStudents: event.data.maxStudents,
        maxStaff: event.data.maxStaff
      })
    }
    toast.add({
      title: props.editing ? 'Tier updated' : 'Tier created',
      color: 'success',
      icon: 'i-lucide-check-circle'
    })
    open.value = false
  } catch (err: unknown) {
    const status = (err as { statusCode?: number, response?: { status?: number } })?.statusCode
      ?? (err as { response?: { status?: number } })?.response?.status
    if (status === 409) {
      errorMessage.value = 'A tier with that slug already exists. Pick a different one.'
    } else if (status === 403) {
      errorMessage.value = 'You don\'t have permission to manage tiers.'
    } else if (status === 404) {
      errorMessage.value = 'This tier no longer exists.'
    } else if (status === 400 || status === 422) {
      errorMessage.value = 'The form values weren\'t accepted by the server. Check each field and try again.'
    } else {
      errorMessage.value = 'Unable to save. Please try again.'
    }
  } finally {
    submitting.value = false
  }
}
</script>

<template>
  <UModal
    v-model:open="open"
    :title="editing ? 'Edit tier' : 'New tier'"
    description="Subscription tiers define the menu of plans a school can be assigned to."
  >
    <template #body>
      <UForm
        :schema="schema"
        :state="state"
        class="flex flex-col gap-4"
        @submit="onSubmit"
      >
        <div class="grid grid-cols-2 gap-3">
          <UFormField
            label="Slug"
            name="slug"
            required
            hint="Lowercase, immutable after create."
          >
            <UInput
              v-model="state.slug"
              class="w-full font-mono text-sm"
              placeholder="e.g. enterprise"
              :disabled="submitting || !!editing"
            />
          </UFormField>
          <UFormField label="Name" name="name" required>
            <UInput
              v-model="state.name"
              class="w-full"
              placeholder="e.g. Enterprise"
              :disabled="submitting"
            />
          </UFormField>
        </div>

        <div class="grid grid-cols-2 gap-3">
          <UFormField label="Monthly price (KES)" name="monthlyPriceKes" required>
            <UInputNumber
              v-model="state.monthlyPriceKes"
              :min="0"
              :max="10_000_000"
              :step="500"
              class="w-full"
              :disabled="submitting"
            />
          </UFormField>
          <UFormField label="Sort order" name="sortOrder" hint="Lower numbers shown first.">
            <UInputNumber
              v-model="state.sortOrder"
              :min="0"
              :max="1000"
              class="w-full"
              :disabled="submitting"
            />
          </UFormField>
        </div>

        <div class="rounded-md ring ring-default p-3 bg-elevated/30 flex flex-col gap-3">
          <div class="text-sm font-medium text-highlighted flex items-center gap-1.5">
            <UIcon name="i-lucide-gauge" class="size-4" />
            Capacity limits
          </div>
          <p class="text-xs text-muted -mt-1">
            Hard caps. New student / staff creates beyond the limit are rejected with a 409. Flip Unlimited off to set a number.
          </p>

          <div class="grid grid-cols-[1fr_auto] gap-3 items-end">
            <UFormField label="Max students" name="maxStudents">
              <UInputNumber
                v-model="state.maxStudents"
                :min="1"
                :max="1_000_000"
                :step="50"
                class="w-full"
                :disabled="submitting || studentsUnlimited"
                :placeholder="studentsUnlimited ? 'Unlimited' : '200'"
              />
            </UFormField>
            <USwitch
              v-model="studentsUnlimited"
              label="Unlimited"
              :disabled="submitting"
            />
          </div>

          <div class="grid grid-cols-[1fr_auto] gap-3 items-end">
            <UFormField label="Max staff" name="maxStaff" hint="Excludes parent/student logins.">
              <UInputNumber
                v-model="state.maxStaff"
                :min="1"
                :max="100_000"
                :step="5"
                class="w-full"
                :disabled="submitting || staffUnlimited"
                :placeholder="staffUnlimited ? 'Unlimited' : '20'"
              />
            </UFormField>
            <USwitch
              v-model="staffUnlimited"
              label="Unlimited"
              :disabled="submitting"
            />
          </div>
        </div>

        <UFormField
          label="Features"
          hint="Toggle which feature flags this tier unlocks for subscribed schools."
        >
          <div class="flex flex-col gap-2 rounded-md ring ring-default p-3 bg-elevated/30">
            <div v-if="catalogPending && catalog.length === 0" class="text-sm text-muted">
              Loading feature catalog…
            </div>
            <div
              v-for="entry in catalog"
              :key="entry.code"
              class="flex items-center justify-between gap-3 py-1"
            >
              <div class="flex flex-col min-w-0">
                <span class="text-sm text-highlighted truncate">{{ entry.label }}</span>
                <span class="text-xs text-muted font-mono truncate">{{ entry.code }}</span>
              </div>
              <USwitch
                :model-value="isFeatureOn(entry.code)"
                :disabled="submitting"
                :aria-label="`Enable ${entry.label}`"
                @update:model-value="(on: boolean) => toggleFeature(entry.code, on)"
              />
            </div>

            <div
              v-if="preservedExtras.length > 0"
              class="border-t border-default pt-2 mt-1 text-xs text-muted flex flex-wrap items-center gap-1.5"
            >
              <UIcon name="i-lucide-info" class="size-3.5" />
              <span class="mr-1">Preserved through save (not in the catalog):</span>
              <UBadge
                v-for="extra in preservedExtras"
                :key="extra"
                color="neutral"
                variant="subtle"
                size="sm"
                class="font-mono"
              >
                {{ extra }}
              </UBadge>
            </div>
          </div>
        </UFormField>

        <UFormField v-if="!editing" label="Status" name="isActive">
          <USwitch
            v-model="state.isActive"
            label="Active"
            :description="state.isActive ? 'Available for new and existing subscriptions.' : 'Hidden from the picker; existing subscriptions still work.'"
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
            :label="editing ? 'Save changes' : 'Create tier'"
          />
        </div>
      </UForm>
    </template>
  </UModal>
</template>
