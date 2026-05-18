<script setup lang="ts">
import { format, parseISO } from 'date-fns'
import { auditActionLabel, type AuditLogDetail } from '~/features/platform-audit/domain/types'

const props = defineProps<{
  entryId: string | null
  loader: (id: string) => Promise<AuditLogDetail | null>
}>()

const open = defineModel<boolean>('open', { default: false })

const entry = ref<AuditLogDetail | null>(null)
const loading = ref(false)
const errorMessage = ref<string | null>(null)

watch(() => [open.value, props.entryId] as const, async ([isOpen, id]) => {
  if (!isOpen || !id) {
    entry.value = null
    errorMessage.value = null
    return
  }
  loading.value = true
  errorMessage.value = null
  try {
    entry.value = await props.loader(id)
    if (!entry.value) {
      errorMessage.value = 'Audit entry not found.'
    }
  } catch {
    errorMessage.value = 'Failed to load audit entry.'
  } finally {
    loading.value = false
  }
})

function formatTimestamp(iso: string): string {
  try {
    return format(parseISO(iso), 'yyyy-MM-dd HH:mm:ss xxx')
  } catch {
    return iso
  }
}
</script>

<template>
  <UModal
    v-model:open="open"
    title="Audit entry"
    :description="entry ? `${auditActionLabel(entry.action)} · ${entry.entityType}` : undefined"
    :ui="{ content: 'max-w-3xl' }"
  >
    <template #body>
      <div v-if="loading" class="flex flex-col gap-2">
        <USkeleton v-for="i in 4" :key="i" class="h-8" />
      </div>

      <UAlert
        v-else-if="errorMessage"
        color="error"
        variant="soft"
        :title="errorMessage"
        icon="i-lucide-circle-alert"
      />

      <div v-else-if="entry" class="flex flex-col gap-4 text-sm">
        <div class="grid grid-cols-2 gap-x-4 gap-y-2">
          <div>
            <div class="text-xs uppercase text-muted">
              Timestamp
            </div>
            <div class="text-default font-mono">
              {{ formatTimestamp(entry.createdAt) }}
            </div>
          </div>
          <div>
            <div class="text-xs uppercase text-muted">
              Action
            </div>
            <div class="text-default">
              {{ auditActionLabel(entry.action) }}
            </div>
          </div>
          <div>
            <div class="text-xs uppercase text-muted">
              School
            </div>
            <div class="text-default">
              {{ entry.schoolSubdomain }}
              <span class="text-muted text-xs">({{ entry.schoolId }})</span>
            </div>
          </div>
          <div>
            <div class="text-xs uppercase text-muted">
              Actor
            </div>
            <div class="text-default">
              <template v-if="entry.userEmail">
                {{ entry.userEmail }}
              </template>
              <template v-else-if="entry.userId">
                <span class="text-dimmed italic">[deleted user]</span>
              </template>
              <template v-else>
                —
              </template>
              <span v-if="entry.actorRole" class="text-muted text-xs ml-1">({{ entry.actorRole }})</span>
              <div v-if="entry.userId" class="text-muted text-xs font-mono">
                {{ entry.userId }}
              </div>
            </div>
          </div>
          <div>
            <div class="text-xs uppercase text-muted">
              Entity
            </div>
            <div class="text-default font-mono">
              {{ entry.entityType }} · {{ entry.entityId }}
            </div>
          </div>
          <div>
            <div class="text-xs uppercase text-muted">
              Code
            </div>
            <div class="text-default">
              {{ entry.code ?? '—' }}
            </div>
          </div>
          <div class="col-span-2">
            <div class="text-xs uppercase text-muted">
              Correlation ID
            </div>
            <div class="text-default font-mono break-all">
              {{ entry.correlationId ?? '—' }}
            </div>
          </div>
        </div>

        <JsonDiff :before="entry.beforeJson" :after="entry.afterJson" />
      </div>

      <div class="flex justify-end pt-3">
        <UButton color="neutral" variant="ghost" @click="open = false">
          Close
        </UButton>
      </div>
    </template>
  </UModal>
</template>
