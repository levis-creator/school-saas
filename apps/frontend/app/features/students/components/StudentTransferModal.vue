<script setup lang="ts">
import { fullName, type ClassListItem, type Student } from '~/features/students/domain/types'

const props = defineProps<{
  student: Student
  classes: ClassListItem[]
}>()

const open = defineModel<boolean>('open', { default: false })
const emit = defineEmits<{ saved: [] }>()

const { transfer } = useStudentMutations()
const toast = useToast()

const targetClassId = ref('')
const submitting = ref(false)
const errorMessage = ref<string | null>(null)

// Can't transfer to the class the student is already in.
const options = computed(() =>
  props.classes
    .filter(c => c.id !== props.student.currentClassId)
    .map(c => ({ label: c.name, value: c.id })))

watch(open, (value) => {
  if (value) {
    targetClassId.value = ''
    errorMessage.value = null
  }
})

async function confirm() {
  if (!targetClassId.value) return
  submitting.value = true
  errorMessage.value = null
  try {
    await transfer(props.student.id, { targetClassId: targetClassId.value, xmin: props.student.xmin })
    toast.add({ title: 'Student transferred', color: 'success', icon: 'i-lucide-check-circle' })
    open.value = false
    emit('saved')
  } catch (err: unknown) {
    // 409 detail covers a stale-write conflict or a class that no longer exists.
    const data = (err as { data?: { detail?: string } })?.data
    errorMessage.value = data?.detail ?? 'Could not transfer the student. Please try again.'
  } finally {
    submitting.value = false
  }
}
</script>

<template>
  <UModal
    v-model:open="open"
    title="Transfer class"
    :description="`Move ${fullName(student)} to a different class.`"
  >
    <template #body>
      <div class="flex flex-col gap-3">
        <UFormField label="Destination class">
          <USelect
            v-model="targetClassId"
            :items="options"
            placeholder="Select a class"
            class="w-full"
            :disabled="submitting || options.length === 0"
          />
        </UFormField>

        <p v-if="options.length === 0" class="text-sm text-muted">
          No other classes are available to transfer to.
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
          :disabled="!targetClassId"
          @click="confirm"
        >
          Transfer
        </UButton>
      </div>
    </template>
  </UModal>
</template>
