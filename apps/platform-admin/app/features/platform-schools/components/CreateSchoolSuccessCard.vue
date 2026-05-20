<script setup lang="ts">
import { useClipboard } from '@vueuse/core'
import type { CreateSchoolResponse } from '~/features/platform-schools/domain/types'

const props = defineProps<{
  response: CreateSchoolResponse
  onCreateAnother: () => void
}>()

const toast = useToast()
const { copy, isSupported } = useClipboard()

async function copyInviteUrl() {
  if (!isSupported.value) {
    toast.add({
      title: 'Clipboard unavailable',
      description: 'Copy the URL manually from the field above.',
      color: 'warning',
      icon: 'i-lucide-circle-alert'
    })
    return
  }
  await copy(props.response.inviteUrl)
  toast.add({
    title: 'Invite link copied',
    color: 'success',
    icon: 'i-lucide-check-circle'
  })
}
</script>

<template>
  <UCard>
    <template #header>
      <div class="flex items-center gap-3">
        <UIcon name="i-lucide-party-popper" class="text-success size-6" />
        <div>
          <h2 class="text-base font-semibold">
            School created
          </h2>
          <p class="text-sm text-muted">
            {{ response.ownerEmail }} has been emailed an invite. They become the school owner on first sign-in.
          </p>
        </div>
      </div>
    </template>

    <div class="flex flex-col gap-4">
      <UFormField label="Invite URL" hint="Share this with the owner if they don't receive the email.">
        <div class="flex items-center gap-2">
          <UInput
            :model-value="response.inviteUrl"
            readonly
            class="flex-1"
            size="sm"
          />
          <UButton
            color="neutral"
            variant="ghost"
            size="sm"
            icon="i-lucide-copy"
            aria-label="Copy invite URL"
            @click="copyInviteUrl"
          />
        </div>
      </UFormField>

      <UFormField label="Dashboard URL">
        <UInput :model-value="response.dashboardUrl" readonly size="sm" />
      </UFormField>
    </div>

    <template #footer>
      <div class="flex justify-end gap-2">
        <UButton color="neutral" variant="ghost" @click="onCreateAnother">
          Create another
        </UButton>
        <UButton
          color="primary"
          :to="`/schools/${response.schoolId}`"
          icon="i-lucide-arrow-right"
          trailing
        >
          View school
        </UButton>
      </div>
    </template>
  </UCard>
</template>
