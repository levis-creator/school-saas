<script setup lang="ts">
import {
  ALLOWED_PHOTO_TYPES,
  fullName,
  studentPhotoSrc,
  type Student
} from '~/features/students/domain/types'

const props = defineProps<{ student: Student }>()

const open = defineModel<boolean>('open', { default: false })
const emit = defineEmits<{ saved: [] }>()

const { uploadPhoto, removePhoto } = useStudentMutations()
const toast = useToast()

const selectedFile = ref<File | null>(null)
const previewUrl = ref<string | null>(null)
const submitting = ref(false)
const errorMessage = ref<string | null>(null)

const accept = ALLOWED_PHOTO_TYPES.join(',')
const hasExistingPhoto = computed(() => Boolean(props.student.photoUrl))
const displaySrc = computed(() => previewUrl.value ?? studentPhotoSrc(props.student.photoUrl))

function clearPreview() {
  if (previewUrl.value) {
    URL.revokeObjectURL(previewUrl.value)
    previewUrl.value = null
  }
}

function reset() {
  selectedFile.value = null
  errorMessage.value = null
  clearPreview()
}

watch(open, (value) => {
  if (value) reset()
})

onBeforeUnmount(clearPreview)

function onFileChange(event: Event) {
  const input = event.target as HTMLInputElement
  const file = input.files?.[0] ?? null
  clearPreview()
  selectedFile.value = file
  errorMessage.value = null
  if (file) {
    previewUrl.value = URL.createObjectURL(file)
  }
}

async function upload() {
  if (!selectedFile.value) return
  submitting.value = true
  errorMessage.value = null
  try {
    await uploadPhoto(props.student.id, selectedFile.value)
    toast.add({ title: 'Photo updated', color: 'success', icon: 'i-lucide-check-circle' })
    open.value = false
    emit('saved')
  } catch (err: unknown) {
    const data = (err as { data?: { detail?: string } })?.data
    errorMessage.value = data?.detail ?? (err as Error)?.message ?? 'Could not upload the photo.'
  } finally {
    submitting.value = false
  }
}

async function remove() {
  submitting.value = true
  errorMessage.value = null
  try {
    await removePhoto(props.student.id)
    toast.add({ title: 'Photo removed', color: 'success', icon: 'i-lucide-check-circle' })
    open.value = false
    emit('saved')
  } catch (err: unknown) {
    const data = (err as { data?: { detail?: string } })?.data
    errorMessage.value = data?.detail ?? 'Could not remove the photo.'
  } finally {
    submitting.value = false
  }
}
</script>

<template>
  <UModal
    v-model:open="open"
    title="Student photo"
    :description="`Upload or remove the photo for ${fullName(student)}.`"
  >
    <template #body>
      <div class="flex flex-col items-center gap-4">
        <UAvatar
          :src="displaySrc"
          :alt="fullName(student)"
          size="3xl"
          icon="i-lucide-user"
        />

        <input
          type="file"
          :accept="accept"
          :disabled="submitting"
          class="block w-full text-sm text-muted file:mr-3 file:rounded-md file:border-0 file:bg-elevated file:px-3 file:py-1.5 file:text-sm file:font-medium file:text-default hover:file:bg-accented"
          @change="onFileChange"
        >

        <p class="text-xs text-muted self-start">
          JPEG, PNG, or WebP. Up to 5 MB.
        </p>

        <UAlert
          v-if="errorMessage"
          color="error"
          variant="soft"
          :title="errorMessage"
          icon="i-lucide-circle-alert"
          class="w-full"
        />
      </div>
    </template>

    <template #footer>
      <div class="flex justify-between gap-2 w-full">
        <UButton
          v-if="hasExistingPhoto"
          color="error"
          variant="ghost"
          icon="i-lucide-trash-2"
          :loading="submitting"
          @click="remove"
        >
          Remove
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
            :disabled="!selectedFile"
            @click="upload"
          >
            Upload
          </UButton>
        </div>
      </div>
    </template>
  </UModal>
</template>
