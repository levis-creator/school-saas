<script setup lang="ts">
import {
  PLATFORM_PERMISSION_GROUPS,
  permissionLabel,
  type PlatformRole
} from '~/features/platform-roles/domain/types'

const props = defineProps<{
  role: PlatformRole
  allPermissions: readonly string[]
  onSave: (roleId: string, permissions: string[]) => Promise<unknown>
}>()

const emit = defineEmits<{
  edit: [role: PlatformRole]
  delete: [role: PlatformRole]
}>()

const SUPER_ADMIN_SLUG = 'super_admin'

const toast = useToast()

const selected = ref<Set<string>>(new Set(props.role.permissions))
const saving = ref(false)
const errorMessage = ref<string | null>(null)

// Re-sync local selection when the parent passes in a refreshed role object.
watch(() => props.role.permissions, (perms) => {
  selected.value = new Set(perms)
})

const isLocked = computed(() => props.role.slug === SUPER_ADMIN_SLUG)

const dirty = computed(() => {
  const current = new Set(props.role.permissions)
  if (current.size !== selected.value.size) return true
  for (const code of selected.value) {
    if (!current.has(code)) return true
  }
  return false
})

// Group all canonical permissions according to the UI layout, falling back
// to "Other" for any permission code the backend returns that we don't have
// in the static grouping (forward-compat against new permissions landing
// before this component is updated).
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
  if (isLocked.value) return
  if (selected.value.has(code)) selected.value.delete(code)
  else selected.value.add(code)
  selected.value = new Set(selected.value) // trigger reactivity
}

function reset() {
  selected.value = new Set(props.role.permissions)
  errorMessage.value = null
}

async function save() {
  if (isLocked.value || !dirty.value) return
  saving.value = true
  errorMessage.value = null
  try {
    await props.onSave(props.role.id, [...selected.value])
    toast.add({
      title: 'Role permissions updated',
      color: 'success',
      icon: 'i-lucide-check-circle'
    })
  } catch (err: unknown) {
    const status = (err as { statusCode?: number, response?: { status?: number } })?.statusCode
      ?? (err as { response?: { status?: number } })?.response?.status
    errorMessage.value = status === 403
      ? 'Only super_admin can change role permissions.'
      : status === 409
        ? 'This role cannot be edited.'
        : 'Failed to save. Please try again.'
  } finally {
    saving.value = false
  }
}
</script>

<template>
  <UCard :ui="{ root: 'ring-default' }">
    <template #header>
      <div class="flex items-center justify-between gap-3">
        <div>
          <div class="flex items-center gap-2">
            <h3 class="text-sm font-semibold text-highlighted">
              {{ role.name }}
            </h3>
            <UBadge
              v-if="role.isSystem"
              color="neutral"
              variant="subtle"
              size="sm"
            >
              System
            </UBadge>
          </div>
          <p class="text-xs text-muted">
            {{ role.description ?? role.slug }}
          </p>
        </div>
        <div class="flex items-center gap-1">
          <UBadge
            v-if="isLocked"
            color="primary"
            variant="subtle"
            size="sm"
          >
            Always all permissions
          </UBadge>
          <UButton
            v-if="!role.isSystem"
            size="xs"
            color="neutral"
            variant="ghost"
            icon="i-lucide-pencil"
            aria-label="Edit role"
            @click="emit('edit', role)"
          />
          <UButton
            v-if="!role.isSystem"
            size="xs"
            color="error"
            variant="ghost"
            icon="i-lucide-trash-2"
            aria-label="Delete role"
            @click="emit('delete', role)"
          />
        </div>
      </div>
    </template>

    <div class="flex flex-col gap-4">
      <div
        v-for="group in groups"
        :key="group.label"
        class="space-y-2"
      >
        <div class="text-xs uppercase text-muted">
          {{ group.label }}
        </div>
        <div class="flex flex-col gap-1">
          <UCheckbox
            v-for="code in group.codes"
            :key="code"
            :model-value="isLocked || selected.has(code)"
            :disabled="isLocked || saving"
            :label="permissionLabel(code)"
            :description="code"
            @update:model-value="toggle(code)"
          />
        </div>
      </div>

      <UAlert
        v-if="errorMessage"
        color="error"
        variant="soft"
        :title="errorMessage"
        icon="i-lucide-circle-alert"
      />
    </div>

    <template v-if="!isLocked" #footer>
      <div class="flex items-center justify-end gap-2">
        <UButton
          size="sm"
          color="neutral"
          variant="ghost"
          :disabled="!dirty || saving"
          @click="reset"
        >
          Reset
        </UButton>
        <UButton
          size="sm"
          :disabled="!dirty"
          :loading="saving"
          @click="save"
        >
          Save changes
        </UButton>
      </div>
    </template>
  </UCard>
</template>
