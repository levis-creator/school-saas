<script setup lang="ts">
const props = defineProps<{
  schoolName: string
  onReactivate: () => Promise<unknown>
}>()

const open = defineModel<boolean>('open', { default: false })

const toast = useToast()
const submitting = ref(false)
const errorMessage = ref<string | null>(null)

watch(open, (value) => {
  if (value) errorMessage.value = null
})

async function confirm() {
  submitting.value = true
  errorMessage.value = null
  try {
    await props.onReactivate()
    toast.add({
      title: `${props.schoolName} reactivated`,
      color: 'success',
      icon: 'i-lucide-check-circle'
    })
    open.value = false
  } catch (err: unknown) {
    const status = (err as { statusCode?: number, response?: { status?: number } })?.statusCode
      ?? (err as { response?: { status?: number } })?.response?.status
    if (status === 404) {
      errorMessage.value = 'School not found. It may have been removed.'
    } else if (status === 409) {
      errorMessage.value = 'School is not in a state that can be reactivated.'
    } else if (status === 403) {
      errorMessage.value = 'You don\'t have permission to reactivate schools.'
    } else {
      errorMessage.value = 'Unable to reactivate this school. Please try again.'
    }
  } finally {
    submitting.value = false
  }
}
</script>

<template>
  <UModal
    v-model:open="open"
    title="Reactivate school"
    :description="`Restore access for all users of ${schoolName}. The action is audit-logged.`"
  >
    <template #body>
      <div class="flex flex-col gap-4">
        <UAlert
          v-if="errorMessage"
          color="error"
          variant="soft"
          :title="errorMessage"
          icon="i-lucide-circle-alert"
        />

        <div class="flex justify-end gap-2 pt-1">
          <UButton
            color="neutral"
            variant="ghost"
            :disabled="submitting"
            @click="open = false"
          >
            Cancel
          </UButton>
          <UButton
            color="success"
            :loading="submitting"
            label="Reactivate"
            @click="confirm"
          />
        </div>
      </div>
    </template>
  </UModal>
</template>
