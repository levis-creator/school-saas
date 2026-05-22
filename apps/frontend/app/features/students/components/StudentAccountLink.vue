<script setup lang="ts">
import type { Student } from '~/features/students/domain/types'

// "Login account" section on the student detail page: links the student record
// to a user account (the student's own login → own-record data scope). Gated on
// students.write; emits `changed` so the page refreshes the linked state.
const props = defineProps<{ student: Student }>()
const emit = defineEmits<{ changed: [] }>()

const { setStudentUser } = useAccountLink()
const toast = useToast()

const open = ref(false)
const linked = computed(() => Boolean(props.student.userId))

async function onSubmit(userId: string | null) {
  await setStudentUser(props.student.id, userId)
  toast.add({
    title: userId ? 'Account linked' : 'Account unlinked',
    color: 'success',
    icon: 'i-lucide-check-circle'
  })
  emit('changed')
}
</script>

<template>
  <UCard :ui="{ root: 'ring-default' }">
    <template #header>
      <div class="flex items-center gap-2">
        <h3 class="text-sm font-medium text-highlighted">
          Login account
        </h3>
        <AccessButton
          can="students.write"
          feature="feature:students"
          :icon="linked ? 'i-lucide-user-cog' : 'i-lucide-user-plus'"
          :label="linked ? 'Manage' : 'Link account'"
          color="neutral"
          variant="outline"
          size="xs"
          class="ms-auto"
          @click="open = true"
        />
      </div>
    </template>

    <div class="flex items-center gap-2 text-sm">
      <template v-if="linked">
        <UIcon name="i-lucide-badge-check" class="size-4 text-success" />
        <span class="text-highlighted">A user account is linked</span>
        <span class="text-muted">— this student can sign in and see only their own record.</span>
      </template>
      <template v-else>
        <UIcon name="i-lucide-user-x" class="size-4 text-muted" />
        <span class="text-muted">No login account linked.</span>
      </template>
    </div>

    <UserPickerModal
      v-model:open="open"
      title="Link student account"
      description="Choose the user account this student signs in with. They'll see only their own record."
      :linked="linked"
      :on-submit="onSubmit"
    />
  </UCard>
</template>
