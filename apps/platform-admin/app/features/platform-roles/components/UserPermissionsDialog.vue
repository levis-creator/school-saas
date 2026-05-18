<script setup lang="ts">
import {
  PLATFORM_PERMISSION_GROUPS,
  permissionLabel,
  type PlatformUserOverride,
  type PlatformUserPermissions
} from '~/features/platform-roles/domain/types'

// Override state per permission code:
//   'inherit' — no override, follow role
//   'grant'   — explicit grant (adds to effective)
//   'deny'    — explicit deny (removes from effective)
type OverrideState = 'inherit' | 'grant' | 'deny'

const props = defineProps<{
  userId: string | null
  operatorName: string | null
}>()

const open = defineModel<boolean>('open', { default: false })

const SUPER_ADMIN_SLUG = 'super_admin'

const toast = useToast()
const perms = useUserPermissions()

const loading = ref(false)
const saving = ref(false)
const errorMessage = ref<string | null>(null)
const data = ref<PlatformUserPermissions | null>(null)
const overrides = reactive<Record<string, OverrideState>>({})

function reset(payload: PlatformUserPermissions) {
  data.value = payload
  for (const code of Object.keys(overrides)) {
    Reflect.deleteProperty(overrides, code)
  }
  for (const code of payload.rolePermissions) {
    overrides[code] = 'inherit'
  }
  for (const o of payload.overrides) {
    overrides[o.permissionCode] = o.isGrant ? 'grant' : 'deny'
  }
}

watch(() => [open.value, props.userId] as const, async ([isOpen, id]) => {
  if (!isOpen || !id) {
    data.value = null
    errorMessage.value = null
    return
  }
  loading.value = true
  errorMessage.value = null
  try {
    const payload = await perms.load(id)
    reset(payload)
  } catch {
    errorMessage.value = 'Failed to load permissions.'
  } finally {
    loading.value = false
  }
})

const isSuperAdmin = computed(() => data.value?.roleSlug === SUPER_ADMIN_SLUG)

// Group permissions for display. Same fallback strategy as the role editor.
const groups = computed(() => {
  if (!data.value) return []
  const all = new Set([
    ...data.value.rolePermissions,
    ...data.value.overrides.map(o => o.permissionCode)
  ])
  // Also include all groups, since overrides can grant perms outside the role.
  for (const g of PLATFORM_PERMISSION_GROUPS) {
    for (const c of g.codes) all.add(c)
  }
  const grouped = new Set<string>()
  const result = PLATFORM_PERMISSION_GROUPS.map(g => ({
    label: g.label,
    codes: g.codes.filter(c => all.has(c)).map((c) => {
      grouped.add(c)
      return c
    })
  })).filter(g => g.codes.length > 0)

  const ungrouped = [...all].filter(c => !grouped.has(c))
  if (ungrouped.length > 0) {
    result.push({ label: 'Uncategorised', codes: ungrouped })
  }
  return result
})

function inheritsValue(code: string): boolean {
  return data.value?.rolePermissions.includes(code) ?? false
}

function setState(code: string, state: OverrideState) {
  if (isSuperAdmin.value) return
  overrides[code] = state
}

const dirty = computed(() => {
  if (!data.value) return false
  const currentOverridesByCode = new Map(
    data.value.overrides.map(o => [o.permissionCode, o.isGrant])
  )
  // Find any state that diverges from the saved overrides.
  for (const [code, state] of Object.entries(overrides)) {
    const savedIsGrant = currentOverridesByCode.get(code)
    if (state === 'inherit') {
      if (savedIsGrant !== undefined) return true
    } else {
      const expected = state === 'grant'
      if (savedIsGrant !== expected) return true
    }
  }
  // Any saved override that no longer appears in our state map means it was
  // dropped from rolePermissions — covered above. We're done.
  return false
})

async function save() {
  if (!props.userId || !data.value || isSuperAdmin.value) return
  saving.value = true
  errorMessage.value = null
  try {
    const payload: PlatformUserOverride[] = Object.entries(overrides)
      .filter(([, state]) => state !== 'inherit')
      .map(([permissionCode, state]) => ({
        permissionCode,
        isGrant: state === 'grant'
      }))
    const updated = await perms.save(props.userId, payload)
    reset(updated)
    toast.add({
      title: 'Permissions updated',
      color: 'success',
      icon: 'i-lucide-check-circle'
    })
    open.value = false
  } catch (err: unknown) {
    const status = (err as { statusCode?: number, response?: { status?: number } })?.statusCode
      ?? (err as { response?: { status?: number } })?.response?.status
    errorMessage.value = status === 403
      ? 'Only super_admin can edit per-user permissions.'
      : status === 409
        ? 'Overrides cannot be applied to super_admin.'
        : 'Failed to save. Please try again.'
  } finally {
    saving.value = false
  }
}

function stateOptions(code: string) {
  const inherits = inheritsValue(code)
  return [
    { label: `Inherit (${inherits ? 'allowed' : 'denied'})`, value: 'inherit' as const },
    { label: 'Grant', value: 'grant' as const },
    { label: 'Deny', value: 'deny' as const }
  ]
}
</script>

<template>
  <UModal
    v-model:open="open"
    :title="operatorName ? `Permissions — ${operatorName}` : 'Permissions'"
    description="Override the role's default permissions per-operator"
    :ui="{ content: 'max-w-3xl' }"
  >
    <template #body>
      <div v-if="loading" class="flex flex-col gap-2">
        <USkeleton v-for="i in 5" :key="i" class="h-8" />
      </div>

      <UAlert
        v-else-if="errorMessage && !data"
        color="error"
        variant="soft"
        :title="errorMessage"
        icon="i-lucide-circle-alert"
      />

      <div v-else-if="data" class="flex flex-col gap-4 text-sm">
        <div class="text-xs text-muted">
          Role: <code>{{ data.roleSlug }}</code>
          <span class="text-dimmed">·</span>
          {{ data.rolePermissions.length }} role permission(s)
          <span class="text-dimmed">·</span>
          {{ data.overrides.length }} override(s)
        </div>

        <UAlert
          v-if="isSuperAdmin"
          color="primary"
          variant="subtle"
          icon="i-lucide-shield-check"
          title="super_admin already has every permission"
          description="Per-user overrides have no effect on super_admin and can't be saved."
        />

        <div v-for="group in groups" :key="group.label" class="space-y-2">
          <div class="text-xs uppercase text-muted">
            {{ group.label }}
          </div>
          <div class="flex flex-col gap-2">
            <div
              v-for="code in group.codes"
              :key="code"
              class="flex items-center justify-between gap-3"
            >
              <div>
                <div class="font-medium">
                  {{ permissionLabel(code) }}
                </div>
                <div class="text-xs text-muted font-mono">
                  {{ code }}
                </div>
              </div>
              <USelect
                :model-value="overrides[code] ?? 'inherit'"
                :items="stateOptions(code)"
                size="sm"
                :disabled="isSuperAdmin || saving"
                @update:model-value="(v: string) => setState(code, v as OverrideState)"
              />
            </div>
          </div>
        </div>

        <UAlert
          v-if="errorMessage && data"
          color="error"
          variant="soft"
          :title="errorMessage"
          icon="i-lucide-circle-alert"
        />

        <div class="flex justify-end gap-2 pt-1">
          <UButton
            color="neutral"
            variant="ghost"
            :disabled="saving"
            @click="open = false"
          >
            Close
          </UButton>
          <UButton
            v-if="!isSuperAdmin"
            :disabled="!dirty"
            :loading="saving"
            @click="save"
          >
            Save overrides
          </UButton>
        </div>
      </div>
    </template>
  </UModal>
</template>
