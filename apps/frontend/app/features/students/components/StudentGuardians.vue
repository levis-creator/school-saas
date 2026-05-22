<script setup lang="ts">
import { guardianFullName, type Guardian } from '~/features/students/domain/guardian'

// Guardians management section for the student detail page. Owns its own list
// (useGuardians) so it can refresh independently of the parent after a
// mutation. All write actions are gated on students.write via AccessButton.
const props = defineProps<{ studentId: string }>()

const studentId = computed(() => props.studentId)
const { data: guardians, pending, error, refresh } = useGuardians(studentId)
const { unlink } = useGuardianMutations()
const { setGuardianUser } = useAccountLink()
const toast = useToast()

const rows = computed<Guardian[]>(() => guardians.value ?? [])
const existingIds = computed(() => rows.value.map(g => g.id))

const formOpen = ref(false)
const formMode = ref<'create' | 'edit'>('create')
const editing = ref<Guardian | null>(null)
const linkOpen = ref(false)

const removeOpen = ref(false)
const removing = ref<Guardian | null>(null)
const removeSubmitting = ref(false)
const removeError = ref<string | null>(null)

const accountOpen = ref(false)
const linkingGuardian = ref<Guardian | null>(null)

function openAccount(guardian: Guardian) {
  linkingGuardian.value = guardian
  accountOpen.value = true
}

async function onLinkAccount(userId: string | null) {
  if (!linkingGuardian.value) return
  await setGuardianUser(props.studentId, linkingGuardian.value.id, userId)
  toast.add({
    title: userId ? 'Account linked' : 'Account unlinked',
    color: 'success',
    icon: 'i-lucide-check-circle'
  })
  await refresh()
}

function openCreate() {
  editing.value = null
  formMode.value = 'create'
  formOpen.value = true
}

function openEdit(guardian: Guardian) {
  editing.value = guardian
  formMode.value = 'edit'
  formOpen.value = true
}

function openRemove(guardian: Guardian) {
  removing.value = guardian
  removeError.value = null
  removeOpen.value = true
}

async function confirmRemove() {
  if (!removing.value) return
  removeSubmitting.value = true
  removeError.value = null
  try {
    await unlink(props.studentId, removing.value.id)
    toast.add({ title: 'Guardian removed', color: 'success', icon: 'i-lucide-check-circle' })
    removeOpen.value = false
    await refresh()
  } catch (err: unknown) {
    const data = (err as { data?: { detail?: string } })?.data
    removeError.value = data?.detail ?? 'Could not remove the guardian. Please try again.'
  } finally {
    removeSubmitting.value = false
  }
}
</script>

<template>
  <UCard :ui="{ root: 'ring-default' }">
    <template #header>
      <div class="flex items-center gap-2">
        <h3 class="text-sm font-medium text-highlighted">
          Guardians
        </h3>
        <div class="ms-auto flex items-center gap-2">
          <AccessButton
            can="students.write"
            feature="feature:students"
            icon="i-lucide-link"
            label="Link existing"
            color="neutral"
            variant="ghost"
            size="xs"
            @click="linkOpen = true"
          />
          <AccessButton
            can="students.write"
            feature="feature:students"
            icon="i-lucide-plus"
            label="Add guardian"
            color="neutral"
            variant="outline"
            size="xs"
            @click="openCreate"
          />
        </div>
      </div>
    </template>

    <div v-if="pending && rows.length === 0" class="space-y-2">
      <USkeleton class="h-12 w-full" />
      <USkeleton class="h-12 w-full" />
    </div>

    <UAlert
      v-else-if="error"
      color="error"
      variant="soft"
      icon="i-lucide-circle-alert"
      title="Couldn't load guardians"
      :description="String((error as Error)?.message ?? error)"
      :actions="[{ label: 'Retry', color: 'neutral', variant: 'outline', onClick: () => refresh() }]"
    />

    <div v-else-if="rows.length === 0" class="flex flex-col items-center gap-1 py-8 text-center">
      <UIcon name="i-lucide-users" class="size-7 text-muted" />
      <p class="text-sm text-muted">
        No guardians recorded yet.
      </p>
    </div>

    <ul v-else class="divide-y divide-default -my-2">
      <li v-for="g in rows" :key="g.id" class="flex items-center gap-3 py-3">
        <div class="min-w-0 flex-1">
          <div class="flex items-center gap-2">
            <span class="text-sm font-medium text-highlighted truncate">{{ guardianFullName(g) }}</span>
            <UBadge
              v-if="g.isPrimaryContact"
              color="primary"
              variant="subtle"
              size="sm"
            >
              Primary
            </UBadge>
            <UBadge
              v-if="g.userId"
              color="success"
              variant="subtle"
              size="sm"
              icon="i-lucide-badge-check"
            >
              Account
            </UBadge>
            <span v-if="g.relationship" class="text-xs text-muted">{{ g.relationship }}</span>
          </div>
          <div class="text-xs text-muted">
            {{ g.phone }}<template v-if="g.email">
              · {{ g.email }}
            </template>
          </div>
        </div>
        <div class="flex items-center gap-1 shrink-0">
          <AccessButton
            can="students.write"
            feature="feature:students"
            :icon="g.userId ? 'i-lucide-user-cog' : 'i-lucide-user-plus'"
            color="neutral"
            variant="ghost"
            size="xs"
            :aria-label="g.userId ? 'Manage guardian account' : 'Link guardian account'"
            @click="openAccount(g)"
          />
          <AccessButton
            can="students.write"
            feature="feature:students"
            icon="i-lucide-pencil"
            color="neutral"
            variant="ghost"
            size="xs"
            aria-label="Edit guardian"
            @click="openEdit(g)"
          />
          <AccessButton
            can="students.write"
            feature="feature:students"
            icon="i-lucide-trash-2"
            color="error"
            variant="ghost"
            size="xs"
            aria-label="Remove guardian"
            @click="openRemove(g)"
          />
        </div>
      </li>
    </ul>

    <GuardianFormModal
      v-model:open="formOpen"
      :student-id="studentId"
      :mode="formMode"
      :guardian="editing"
      @saved="refresh"
    />
    <GuardianLinkModal
      v-model:open="linkOpen"
      :student-id="studentId"
      :existing-ids="existingIds"
      @saved="refresh"
    />

    <UserPickerModal
      v-model:open="accountOpen"
      title="Link guardian account"
      description="Choose the user account for this guardian. They'll sign in and see only their children."
      :linked="Boolean(linkingGuardian?.userId)"
      :on-submit="onLinkAccount"
    />

    <UModal
      v-model:open="removeOpen"
      title="Remove guardian"
      :description="removing ? `Remove ${guardianFullName(removing)} from this student? The guardian record is kept if linked to other students.` : ''"
    >
      <template #body>
        <UAlert
          v-if="removeError"
          color="error"
          variant="soft"
          :title="removeError"
          icon="i-lucide-circle-alert"
        />
      </template>
      <template #footer>
        <div class="flex justify-end gap-2 w-full">
          <UButton
            color="neutral"
            variant="ghost"
            :disabled="removeSubmitting"
            @click="removeOpen = false"
          >
            Cancel
          </UButton>
          <UButton color="error" :loading="removeSubmitting" @click="confirmRemove">
            Remove
          </UButton>
        </div>
      </template>
    </UModal>
  </UCard>
</template>
