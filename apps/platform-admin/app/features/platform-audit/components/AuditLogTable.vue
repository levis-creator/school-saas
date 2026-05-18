<script setup lang="ts">
import { formatDistanceToNow, parseISO } from 'date-fns'
import type { ListAuditLogsParams } from '~/features/platform-audit/application/ports'
import {
  AUDIT_ACTIONS,
  AuditAction,
  auditActionLabel,
  type AuditLogEntry
} from '~/features/platform-audit/domain/types'

const params = ref<ListAuditLogsParams>({
  page: 1,
  pageSize: 25,
  filter: {}
})

const { data, pending, error, refresh } = useAuditLogs(params)
const loadDetail = useAuditLogDetail()

const filter = reactive({
  schoolId: null as string | null,
  userId: '',
  action: undefined as AuditAction | undefined,
  entityType: '',
  code: '',
  // HTML5 date inputs give us YYYY-MM-DD; we convert to ISO at commit time
  // so the backend sees a proper DateTimeOffset (start-of-day UTC and
  // exclusive-end-of-next-day for the `to` field).
  fromDate: '',
  toDate: ''
})

function dateToIso(value: string, endExclusive = false): string | undefined {
  if (!value) return undefined
  const date = new Date(`${value}T00:00:00Z`)
  if (Number.isNaN(date.getTime())) return undefined
  if (endExclusive) date.setUTCDate(date.getUTCDate() + 1)
  return date.toISOString()
}

let debounce: ReturnType<typeof setTimeout> | undefined
function commitFilter() {
  clearTimeout(debounce)
  debounce = setTimeout(() => {
    params.value = {
      page: 1,
      pageSize: params.value.pageSize,
      filter: {
        schoolId: filter.schoolId || undefined,
        userId: filter.userId.trim() || undefined,
        action: filter.action,
        entityType: filter.entityType.trim() || undefined,
        code: filter.code.trim() || undefined,
        from: dateToIso(filter.fromDate),
        to: dateToIso(filter.toDate, true)
      }
    }
  }, 250)
}

watch(filter, commitFilter, { deep: true })

const csvDownloading = ref(false)

async function downloadCsv() {
  csvDownloading.value = true
  try {
    const api = useApi()
    const blob = await api<Blob>('/platform/audit-log/export', {
      params: {
        schoolId: filter.schoolId || undefined,
        userId: filter.userId.trim() || undefined,
        action: filter.action,
        entityType: filter.entityType.trim() || undefined,
        code: filter.code.trim() || undefined,
        from: dateToIso(filter.fromDate),
        to: dateToIso(filter.toDate, true)
      },
      responseType: 'blob'
    })

    const url = URL.createObjectURL(blob)
    const link = document.createElement('a')
    link.href = url
    const stamp = new Date().toISOString().replace(/[:.]/g, '-').slice(0, 19)
    link.download = `audit-log-${stamp}.csv`
    document.body.appendChild(link)
    link.click()
    document.body.removeChild(link)
    URL.revokeObjectURL(url)
  } finally {
    csvDownloading.value = false
  }
}

const actionOptions = [
  { label: 'Any action', value: undefined },
  ...AUDIT_ACTIONS.map(a => ({ label: a.label, value: a.value }))
]

function age(iso: string): string {
  try {
    return formatDistanceToNow(parseISO(iso), { addSuffix: true })
  } catch {
    return iso
  }
}

type Color = 'success' | 'warning' | 'error' | 'primary' | 'neutral'

function actionColor(action: AuditAction): Color {
  switch (action) {
    case AuditAction.Created: return 'success'
    case AuditAction.Updated: return 'warning'
    case AuditAction.Deleted: return 'error'
    case AuditAction.SoftDeleted: return 'neutral'
    case AuditAction.BusinessEvent: return 'primary'
    default: return 'neutral'
  }
}

const rows = computed<AuditLogEntry[]>(() => data.value?.items ?? [])
const total = computed(() => data.value?.total ?? 0)
const page = computed({
  get: () => params.value.page ?? 1,
  set: (value: number) => {
    params.value = { ...params.value, page: value }
  }
})
const pageSize = computed(() => params.value.pageSize ?? 25)
const totalPages = computed(() => Math.max(1, Math.ceil(total.value / pageSize.value)))

const detailOpen = ref(false)
const detailId = ref<string | null>(null)

function openDetail(row: AuditLogEntry) {
  detailId.value = row.id
  detailOpen.value = true
}
</script>

<template>
  <section class="flex flex-col gap-3">
    <div class="grid grid-cols-1 sm:grid-cols-2 lg:grid-cols-5 gap-2">
      <SchoolSelect v-model="filter.schoolId" placeholder="Any school" />
      <UInput
        v-model="filter.userId"
        size="sm"
        placeholder="User ID (uuid)"
        icon="i-lucide-user"
      />
      <USelect
        v-model="filter.action"
        size="sm"
        :items="actionOptions"
        placeholder="Any action"
      />
      <UInput
        v-model="filter.entityType"
        size="sm"
        placeholder="Entity type"
        icon="i-lucide-database"
      />
      <UInput
        v-model="filter.code"
        size="sm"
        placeholder="Code (substring)"
        icon="i-lucide-tag"
      />
    </div>

    <div class="grid grid-cols-1 sm:grid-cols-2 gap-2">
      <UFormField label="From" size="sm">
        <UInput
          v-model="filter.fromDate"
          type="date"
          size="sm"
          class="w-full"
        />
      </UFormField>
      <UFormField label="To (inclusive)" size="sm">
        <UInput
          v-model="filter.toDate"
          type="date"
          size="sm"
          class="w-full"
        />
      </UFormField>
    </div>

    <div class="flex items-center justify-between gap-3 flex-wrap">
      <span class="text-xs text-muted">
        {{ total }} entr{{ total === 1 ? 'y' : 'ies' }}
        · page {{ page }} / {{ totalPages }}
      </span>
      <div class="flex items-center gap-2">
        <UButton
          size="xs"
          color="neutral"
          variant="outline"
          icon="i-lucide-download"
          :loading="csvDownloading"
          @click="downloadCsv"
        >
          Export CSV
        </UButton>
        <UButton
          size="xs"
          color="neutral"
          variant="ghost"
          icon="i-lucide-refresh-cw"
          :loading="pending"
          @click="refresh()"
        >
          Refresh
        </UButton>
      </div>
    </div>

    <UAlert
      v-if="error"
      color="error"
      variant="soft"
      icon="i-lucide-circle-alert"
      title="Couldn't load audit log"
      :description="String(error)"
    />

    <UCard :ui="{ root: 'ring-default', body: 'p-0 sm:p-0' }">
      <div v-if="pending && rows.length === 0" class="p-4 flex flex-col gap-2">
        <USkeleton v-for="i in 5" :key="i" class="h-10" />
      </div>

      <div v-else-if="rows.length === 0" class="p-6 text-sm text-muted text-center">
        No audit entries match the current filters.
      </div>

      <table v-else class="w-full text-sm">
        <thead class="text-xs uppercase text-muted bg-elevated/40">
          <tr>
            <th class="text-start font-medium px-4 py-2">
              When
            </th>
            <th class="text-start font-medium px-4 py-2">
              School
            </th>
            <th class="text-start font-medium px-4 py-2">
              Actor
            </th>
            <th class="text-start font-medium px-4 py-2">
              Action
            </th>
            <th class="text-start font-medium px-4 py-2">
              Entity
            </th>
            <th class="text-start font-medium px-4 py-2">
              Code
            </th>
            <th class="px-4 py-2 w-px" />
          </tr>
        </thead>
        <tbody>
          <tr
            v-for="row in rows"
            :key="row.id"
            class="border-t border-default hover:bg-elevated/20 cursor-pointer"
            @click="openDetail(row)"
          >
            <td class="px-4 py-2 text-muted whitespace-nowrap">
              {{ age(row.createdAt) }}
            </td>
            <td class="px-4 py-2 text-default">
              {{ row.schoolSubdomain }}
            </td>
            <td class="px-4 py-2 text-muted">
              <div class="flex flex-col">
                <template v-if="row.userEmail">
                  <span>{{ row.userEmail }}</span>
                </template>
                <template v-else-if="row.userId">
                  <span>
                    <span class="text-dimmed italic">[deleted]</span>
                    <span class="text-dimmed font-mono text-xs ml-1">{{ row.userId.slice(0, 8) }}</span>
                  </span>
                </template>
                <template v-else>
                  <span>—</span>
                </template>
                <span v-if="row.actorRole" class="text-dimmed text-xs">
                  {{ row.actorRole }}
                </span>
              </div>
            </td>
            <td class="px-4 py-2">
              <UBadge :color="actionColor(row.action)" variant="subtle" size="sm">
                {{ auditActionLabel(row.action) }}
              </UBadge>
            </td>
            <td class="px-4 py-2 text-default font-mono text-xs">
              {{ row.entityType }}
            </td>
            <td class="px-4 py-2 text-muted">
              {{ row.code ?? '—' }}
            </td>
            <td class="px-4 py-2 text-end">
              <UIcon name="i-lucide-chevron-right" class="size-4 text-muted" />
            </td>
          </tr>
        </tbody>
      </table>
    </UCard>

    <div class="flex items-center justify-end gap-2">
      <UButton
        size="sm"
        color="neutral"
        variant="ghost"
        icon="i-lucide-chevron-left"
        :disabled="page <= 1 || pending"
        @click="page = page - 1"
      >
        Prev
      </UButton>
      <UButton
        size="sm"
        color="neutral"
        variant="ghost"
        trailing-icon="i-lucide-chevron-right"
        :disabled="page >= totalPages || pending"
        @click="page = page + 1"
      >
        Next
      </UButton>
    </div>

    <AuditLogDetailDialog
      v-model:open="detailOpen"
      :entry-id="detailId"
      :loader="loadDetail"
    />
  </section>
</template>
