<script setup lang="ts">
import { refDebounced } from '@vueuse/core'
import { userLookupName, type UserLookupItem } from '~/features/students/domain/accountLink'

// Generic "link a user account" picker. Searches users (GET /users) and emits
// the chosen user id, or null to unlink. The parent performs the actual link
// call and owns success/refresh. Reused for student + guardian linking.
const props = defineProps<{
  title: string
  description?: string
  // Whether an account is already linked (enables the Unlink action).
  linked: boolean
  // Performs the link/unlink; the modal owns error display + closing on success.
  onSubmit: (userId: string | null) => Promise<void>
}>()

const open = defineModel<boolean>('open', { default: false })

const { searchUsers } = useAccountLink()

const queryInput = ref('')
const query = refDebounced(queryInput, 300)
const results = ref<UserLookupItem[]>([])
const searching = ref(false)
const selectedId = ref<string | null>(null)
const submitting = ref(false)
const errorMessage = ref<string | null>(null)

watch(open, (value) => {
  if (value) {
    queryInput.value = ''
    results.value = []
    selectedId.value = null
    errorMessage.value = null
  }
})

watch(query, async (q) => {
  searching.value = true
  try {
    results.value = await searchUsers(q)
  } catch {
    results.value = []
  } finally {
    searching.value = false
  }
})

async function submit(userId: string | null) {
  submitting.value = true
  errorMessage.value = null
  try {
    await props.onSubmit(userId)
    open.value = false
  } catch (err: unknown) {
    // 400 (non-member) / 409 (already linked elsewhere) carry a detail message.
    const data = (err as { data?: { detail?: string } })?.data
    errorMessage.value = data?.detail ?? 'Could not update the linked account. Please try again.'
  } finally {
    submitting.value = false
  }
}
</script>

<template>
  <UModal v-model:open="open" :title="title" :description="description">
    <template #body>
      <div class="flex flex-col gap-3">
        <UInput
          v-model="queryInput"
          icon="i-lucide-search"
          placeholder="Search users by name or email"
          :loading="searching"
          class="w-full"
        />

        <div class="max-h-64 overflow-y-auto rounded-md border border-default divide-y divide-default">
          <p v-if="results.length === 0" class="px-3 py-6 text-center text-sm text-muted">
            {{ queryInput ? 'No matching users.' : 'Type to search users.' }}
          </p>
          <button
            v-for="u in results"
            :key="u.id"
            type="button"
            class="flex w-full items-center justify-between gap-3 px-3 py-2 text-start hover:bg-elevated/40"
            :class="selectedId === u.id ? 'bg-elevated/60' : ''"
            @click="selectedId = u.id"
          >
            <span class="min-w-0">
              <span class="block text-sm font-medium text-highlighted truncate">{{ userLookupName(u) }}</span>
              <span class="block text-xs text-muted truncate">{{ u.email }} · {{ u.roleSlug }}</span>
            </span>
            <UIcon v-if="selectedId === u.id" name="i-lucide-check" class="size-4 text-primary shrink-0" />
          </button>
        </div>

        <UAlert
          v-if="errorMessage"
          color="error"
          variant="soft"
          :title="errorMessage"
          icon="i-lucide-circle-alert"
        />
      </div>
    </template>

    <template #footer>
      <div class="flex justify-between gap-2 w-full">
        <UButton
          v-if="linked"
          color="error"
          variant="ghost"
          icon="i-lucide-unlink"
          :disabled="submitting"
          @click="submit(null)"
        >
          Unlink
        </UButton>
        <div class="flex justify-end gap-2 ms-auto">
          <UButton
            color="neutral"
            variant="ghost"
            :disabled="submitting"
            @click="open = false"
          >
            Cancel
          </UButton>
          <UButton
            color="primary"
            :loading="submitting"
            :disabled="!selectedId"
            @click="submit(selectedId)"
          >
            Link account
          </UButton>
        </div>
      </div>
    </template>
  </UModal>
</template>
