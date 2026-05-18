<script setup lang="ts">
import type { PlatformRole } from '~/features/platform-roles/domain/types'

const {
  data,
  pending,
  error,
  refresh,
  createRole,
  updateRole,
  deleteRole,
  updateRolePermissions
} = usePlatformRoles()

const toast = useToast()

const roles = computed(() => data.value?.roles ?? [])
const allPermissions = computed(() => data.value?.allPermissions ?? [])

const showCreate = ref(false)
const showEdit = ref(false)
const editing = ref<PlatformRole | null>(null)
const deletingId = ref<string | null>(null)

function onEdit(role: PlatformRole) {
  editing.value = role
  showEdit.value = true
}

async function onDelete(role: PlatformRole) {
  if (!confirm(`Delete role "${role.name}"? This cannot be undone.`)) return
  deletingId.value = role.id
  try {
    await deleteRole(role.id)
    toast.add({ title: 'Role deleted', color: 'success', icon: 'i-lucide-check-circle' })
  } catch (err: unknown) {
    const status = (err as { statusCode?: number, response?: { status?: number } })?.statusCode
      ?? (err as { response?: { status?: number } })?.response?.status
    const message = status === 409
      ? 'This role can\'t be deleted (it\'s a system role or still has operators assigned).'
      : status === 403
        ? 'You don\'t have permission to delete roles.'
        : (err as Error)?.message ?? 'Delete failed.'
    toast.add({ title: 'Delete failed', description: message, color: 'error', icon: 'i-lucide-circle-alert' })
  } finally {
    deletingId.value = null
  }
}
</script>

<template>
  <section class="flex flex-col gap-3">
    <div class="flex items-center justify-between gap-3 flex-wrap">
      <p class="text-sm text-muted">
        Toggle the permissions assigned to each role. Changes take effect on
        the next login. <code class="text-xs">super_admin</code> always has
        every permission. System roles can have their permissions edited but
        cannot be renamed or deleted.
      </p>
      <div class="flex items-center gap-2">
        <UButton
          size="xs"
          color="neutral"
          variant="ghost"
          icon="i-lucide-refresh-cw"
          :loading="pending"
          @click="refresh()"
        >
          Refresh
        </UButton>
        <UButton
          size="sm"
          icon="i-lucide-plus"
          @click="showCreate = true"
        >
          New role
        </UButton>
      </div>
    </div>

    <UAlert
      v-if="error"
      color="error"
      variant="soft"
      icon="i-lucide-circle-alert"
      title="Couldn't load roles"
      :description="String(error)"
    />

    <div v-if="pending && roles.length === 0" class="grid grid-cols-1 lg:grid-cols-2 gap-4">
      <USkeleton v-for="i in 4" :key="i" class="h-64" />
    </div>

    <div v-else class="grid grid-cols-1 lg:grid-cols-2 gap-4">
      <RolePermissionEditor
        v-for="role in roles"
        :key="role.id"
        :role="role"
        :all-permissions="allPermissions"
        :on-save="updateRolePermissions"
        @edit="onEdit"
        @delete="onDelete"
      />
    </div>

    <CreatePlatformRoleDialog
      v-model:open="showCreate"
      :all-permissions="allPermissions"
      :on-create="createRole"
    />
    <EditPlatformRoleDialog
      v-model:open="showEdit"
      :role="editing"
      :on-save="updateRole"
    />
  </section>
</template>
