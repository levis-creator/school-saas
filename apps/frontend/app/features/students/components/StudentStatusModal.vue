<script setup lang="ts">
import {
  StudentStatus,
  studentStatusLabel,
  fullName,
  type Student
} from '~/features/students/domain/types'

const props = defineProps<{ student: Student }>()

const open = defineModel<boolean>('open', { default: false })
const emit = defineEmits<{ saved: [] }>()

const { changeStatus } = useStudentMutations()
const toast = useToast()

const selected = ref<StudentStatus>(props.student.status)
const submitting = ref(false)
const errorMessage = ref<string | null>(null)

const options = (Object.values(StudentStatus) as StudentStatus[])
  .map(s => ({ label: studentStatusLabel(s), value: s }))

const unchanged = computed(() => selected.value === props.student.status)

watch(open, (value) => {
  if (value) {
    selected.value = props.student.status
    errorMessage.value = null
  }
})

async function confirm() {
  if (unchanged.value) return
  submitting.value = true
  errorMessage.value = null
  try {
    await changeStatus(props.student, selected.value)
    toast.add({ title: 'Status updated', color: 'success', icon: 'i-lucide-check-circle' })
    open.value = false
    emit('saved')
  } catch (err: unknown) {
    // 409 detail covers a stale write or the tier-capacity cap on reactivation.
    const data = (err as { data?: { detail?: string } })?.data
    errorMessage.value = data?.detail ?? 'Could not update the status. Please try again.'
  } finally {
    submitting.value = false
  }
}
</script>

<template>
  <UModal
    v-model:open="open"
    title="Change status"
    :description="`Update the enrolment status for ${fullName(student)}.`"
  >
    <template #body>
      <div class="flex flex-col gap-3">
        <UFormField label="Status">
          <USelect
            v-model="selected"
            :items="options"
            class="w-full"
            :disabled="submitting"
          />
        </UFormField>

        <p class="text-xs text-muted">
          Reactivating a student to <span class="font-medium">Active</span> requires
          headroom under your subscription's student cap.
        </p>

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
      <div class="flex justify-end gap-2">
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
          :disabled="unchanged"
          @click="confirm"
        >
          Save status
        </UButton>
      </div>
    </template>
  </UModal>
</template>
