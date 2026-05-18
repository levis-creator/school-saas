<script setup lang="ts">
const props = defineProps<{
  schoolId: string
  schoolName: string
  subdomain: string
}>()

const canImpersonate = useCan('platform.impersonate')
const { impersonate } = useImpersonation()

const open = ref(false)
const busy = ref(false)

async function onConfirm(input: { userId: string, reason: string }) {
  busy.value = true
  try {
    await impersonate({
      schoolId: props.schoolId,
      subdomain: props.subdomain,
      userId: input.userId,
      reason: input.reason
    })
  } finally {
    // No reset of busy in the happy path — the page is navigating away — but
    // on error the dialog handles the toast and we want the button usable again.
    busy.value = false
  }
}
</script>

<template>
  <template v-if="canImpersonate">
    <UButton
      size="sm"
      color="warning"
      variant="soft"
      icon="i-lucide-user-check"
      :loading="busy"
      @click="open = true"
    >
      Impersonate
    </UButton>

    <ImpersonateConfirmDialog
      v-model:open="open"
      :school-name="schoolName"
      :subdomain="subdomain"
      :on-confirm="onConfirm"
    />
  </template>
</template>
