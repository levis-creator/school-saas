<script setup lang="ts">
import { formatDistanceToNow, parseISO } from 'date-fns'

// Renders only when there's an active impersonation session. Sits above the
// dashboard chrome so the operator can't miss that every action they take is
// recorded against their platform user.
const { data: session, endSession } = useSchoolSession()

const expiresIn = computed(() => {
  if (!session.value?.expiresAt) return ''
  try {
    return formatDistanceToNow(parseISO(session.value.expiresAt), { addSuffix: true })
  } catch {
    return ''
  }
})

const ending = ref(false)

async function onEnd() {
  ending.value = true
  try {
    await endSession()
  } finally {
    ending.value = false
  }
}
</script>

<template>
  <div
    v-if="session?.impersonating"
    class="bg-warning/15 border-b border-warning/40 text-warning-700 dark:text-warning-300 px-4 py-2 flex items-center gap-3 text-sm"
    role="alert"
  >
    <UIcon name="i-lucide-shield-alert" class="size-4 shrink-0" />
    <div class="flex-1 min-w-0">
      <span class="font-medium">Impersonation active.</span>
      You're acting as a school user on behalf of a platform operator.
      Every action is audit-logged.
      <span v-if="expiresIn" class="text-muted">Session ends {{ expiresIn }}.</span>
    </div>
    <UButton
      size="xs"
      color="warning"
      variant="soft"
      icon="i-lucide-log-out"
      :loading="ending"
      @click="onEnd"
    >
      End impersonation
    </UButton>
  </div>
</template>
