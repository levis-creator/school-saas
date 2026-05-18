<script setup lang="ts">
import { formatDistanceToNow, parseISO } from 'date-fns'
import type { ListPlatformUsersParams } from '~/features/platform-users/application/ports'
import type { PlatformOperator } from '~/features/platform-users/domain/types'
import { UserStatus, platformRoleLabel } from '~/features/platform-users/domain/types'

const toast = useToast()

const params = ref<ListPlatformUsersParams>({ page: 1, pageSize: 25, search: '' })
const { data, pending, error, refresh, createOperator, deactivateOperator } = usePlatformUsers(params)

const search = ref('')
let debounceHandle: ReturnType<typeof setTimeout> | undefined
watch(search, (value) => {
  clearTimeout(debounceHandle)
  debounceHandle = setTimeout(() => {
    params.value = { ...params.value, page: 1, search: value.trim() || undefined }
  }, 250)
})

const showCreate = ref(false)
const deactivatingId = ref<string | null>(null)

const permissionsOpen = ref(false)
const permissionsUserId = ref<string | null>(null)
const permissionsUserName = ref<string | null>(null)

function openPermissions(row: PlatformOperator) {
  permissionsUserId.value = row.id
  permissionsUserName.value = `${row.firstName} ${row.lastName}`
  permissionsOpen.value = true
}

type Color = 'success' | 'warning' | 'error' | 'neutral'

function statusColor(status: UserStatus): Color {
  switch (status) {
    case UserStatus.Active: return 'success'
    case UserStatus.PendingVerification: return 'warning'
    case UserStatus.Disabled: return 'error'
    default: return 'neutral'
  }
}

function statusLabel(status: UserStatus): string {
  switch (status) {
    case UserStatus.Active: return 'Active'
    case UserStatus.PendingVerification: return 'Pending verification'
    case UserStatus.Disabled: return 'Disabled'
    default: return 'Unknown'
  }
}

function age(iso: string): string {
  try {
    return formatDistanceToNow(parseISO(iso), { addSuffix: true })
  } catch {
    return iso
  }
}

const rows = computed<PlatformOperator[]>(() => data.value?.items ?? [])
const total = computed(() => data.value?.total ?? 0)

async function onDeactivate(row: PlatformOperator) {
  if (!confirm(`Deactivate ${row.firstName} ${row.lastName} (${row.email})?`)) return
  deactivatingId.value = row.id
  try {
    await deactivateOperator(row.id)
    toast.add({ title: 'Operator deactivated', color: 'success', icon: 'i-lucide-check-circle' })
  } catch (err: unknown) {
    const status = (err as { statusCode?: number, response?: { status?: number } })?.statusCode
      ?? (err as { response?: { status?: number } })?.response?.status
    const message = status === 409
      ? 'Cannot deactivate this operator (self-deactivate or last super_admin).'
      : (err as Error)?.message ?? 'Deactivate failed'
    toast.add({ title: 'Deactivate failed', description: message, color: 'error', icon: 'i-lucide-circle-alert' })
  } finally {
    deactivatingId.value = null
  }
}
</script>

<template>
  <section class="flex flex-col gap-3">
    <div class="flex items-center justify-between gap-3 flex-wrap">
      <div class="flex items-center gap-2">
        <UInput
          v-model="search"
          icon="i-lucide-search"
          placeholder="Search by name or email"
          size="sm"
          class="w-64"
        />
        <span class="text-xs text-muted">
          {{ total }} operator{{ total === 1 ? '' : 's' }}
        </span>
      </div>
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
          New operator
        </UButton>
      </div>
    </div>

    <UAlert
      v-if="error"
      color="error"
      variant="soft"
      icon="i-lucide-circle-alert"
      title="Couldn't load operators"
      :description="String(error)"
    />

    <UCard :ui="{ root: 'ring-default', body: 'p-0 sm:p-0' }">
      <div v-if="pending && rows.length === 0" class="p-4 flex flex-col gap-2">
        <USkeleton v-for="i in 3" :key="i" class="h-10" />
      </div>

      <div v-else-if="rows.length === 0" class="p-6 text-sm text-muted text-center">
        No operators match.
      </div>

      <table v-else class="w-full text-sm">
        <thead class="text-xs uppercase text-muted bg-elevated/40">
          <tr>
            <th class="text-start font-medium px-4 py-2">
              Name
            </th>
            <th class="text-start font-medium px-4 py-2">
              Email
            </th>
            <th class="text-start font-medium px-4 py-2">
              Role
            </th>
            <th class="text-start font-medium px-4 py-2">
              Status
            </th>
            <th class="text-start font-medium px-4 py-2">
              Created
            </th>
            <th class="px-4 py-2 w-px" />
          </tr>
        </thead>
        <tbody>
          <tr
            v-for="row in rows"
            :key="row.id"
            class="border-t border-default hover:bg-elevated/20"
          >
            <td class="px-4 py-2 font-medium text-highlighted">
              {{ row.firstName }} {{ row.lastName }}
            </td>
            <td class="px-4 py-2 text-muted">
              {{ row.email }}
            </td>
            <td class="px-4 py-2 text-muted">
              {{ platformRoleLabel(row.roleSlug) }}
            </td>
            <td class="px-4 py-2">
              <UBadge :color="statusColor(row.status)" variant="subtle" size="sm">
                {{ statusLabel(row.status) }}
              </UBadge>
            </td>
            <td class="px-4 py-2 text-muted">
              {{ age(row.createdAt) }}
            </td>
            <td class="px-4 py-2 text-end">
              <div class="flex items-center justify-end gap-1">
                <UButton
                  size="xs"
                  color="neutral"
                  variant="ghost"
                  icon="i-lucide-key-round"
                  @click="openPermissions(row)"
                >
                  Permissions
                </UButton>
                <UButton
                  size="xs"
                  color="error"
                  variant="ghost"
                  icon="i-lucide-user-x"
                  :loading="deactivatingId === row.id"
                  @click="onDeactivate(row)"
                >
                  Deactivate
                </UButton>
              </div>
            </td>
          </tr>
        </tbody>
      </table>
    </UCard>

    <CreatePlatformUserDialog v-model:open="showCreate" :on-create="createOperator" />
    <UserPermissionsDialog
      v-model:open="permissionsOpen"
      :user-id="permissionsUserId"
      :operator-name="permissionsUserName"
    />
  </section>
</template>
