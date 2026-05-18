<script setup lang="ts">
import * as z from 'zod'
import type { FormSubmitEvent } from '@nuxt/ui'
import {
  PLATFORM_PERMISSION_GROUPS,
  permissionLabel,
  type CreatePlatformRoleInput
} from '~/features/platform-roles/domain/types'

const props = defineProps<{
  allPermissions: readonly string[]
  onCreate: (input: CreatePlatformRoleInput) => Promise<unknown>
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

const selected = ref<Set<string>>(new Set())
const submitting = ref(false)
const errorMessage = ref<string | null>(null)

function reset() {
  state.name = ''
  state.description = ''
  selected.value = new Set()
  errorMessage.value = null
}

watch(open, (value) => {
  if (value) reset()
})

// Group all available permissions by the registered UI grouping.
const groups = computed(() => {
  const grouped = new Set<string>()
  const result = PLATFORM_PERMISSION_GROUPS.map(g => ({
    label: g.label,
    codes: g.codes.filter((c) => {
      grouped.add(c)
      return props.allPermissions.includes(c)
    })
  })).filter(g => g.codes.length > 0)

  const ungrouped = props.allPermissions.filter(c => !grouped.has(c))
  if (ungrouped.length > 0) {
    result.push({ label: 'Uncategorised', codes: ungrouped })
  }
  return result
})

function toggle(code: string) {
  if (selected.value.has(code)) selected.value.delete(code)
  else selected.value.add(code)
  selected.value = new Set(selected.value)
}

async function onSubmit(event: FormSubmitEvent<Form>) {
  submitting.value = true
  errorMessage.value = null
  try {
    await props.onCreate({
      name: event.data.name,
      description: event.data.description?.trim() || null,
      permissions: [...selected.value]
    })
    toast.add({ title: 'Role created', color: 'success', icon: 'i-lucide-check-circle' })
    open.value = false
  } catch (err: unknown) {
    const status = (err as { statusCode?: number, response?: { status?: number } })?.statusCode
      ?? (err as { response?: { status?: number } })?.response?.status
    errorMessage.value = status === 409
      ? 'A role with that name already exists.'
      : status === 400
        ? 'Validation failed — check name and permissions.'
        : status === 403
          ? 'You don\'t have permission to create roles.'
          : 'Failed to create role. Please try again.'
  } finally {
    submitting.value = false
  }
}
</script>

<template>
  <UModal
    v-model:open="open"
    title="New platform role"
    description="Create a custom role for your operators"
    :ui="{ content: 'max-w-2xl' }"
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
            placeholder="e.g. Auditor"
            class="w-full"
            :disabled="submitting"
          />
        </UFormField>

        <UFormField label="Description" name="description">
          <UInput
            v-model="state.description"
            placeholder="What does this role do?"
            class="w-full"
            :disabled="submitting"
          />
        </UFormField>

        <div class="flex flex-col gap-3">
          <div class="text-xs uppercase text-muted">
            Initial permissions (optional)
          </div>
          <div
            v-for="group in groups"
            :key="group.label"
            class="space-y-1"
          >
            <div class="text-xs font-semibold text-muted">
              {{ group.label }}
            </div>
            <div class="flex flex-col gap-1">
              <UCheckbox
                v-for="code in group.codes"
                :key="code"
                :model-value="selected.has(code)"
                :disabled="submitting"
                :label="permissionLabel(code)"
                :description="code"
                @update:model-value="toggle(code)"
              />
            </div>
          </div>
        </div>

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
          <UButton type="submit" :loading="submitting" label="Create role" />
        </div>
      </UForm>
    </template>
  </UModal>
</template>
