<script setup lang="ts">
import type { AnnouncementSeverity } from '~/features/announcements/domain/types'

const { data: announcements } = useActiveAnnouncements()

type SeverityStyle = {
  bg: string
  text: string
  icon: string
}

const STYLE_BY_SEVERITY: Record<AnnouncementSeverity, SeverityStyle> = {
  Info: {
    bg: 'bg-info/15 border-info/40',
    text: 'text-info-700 dark:text-info-300',
    icon: 'i-lucide-info'
  },
  Warning: {
    bg: 'bg-warning/15 border-warning/40',
    text: 'text-warning-700 dark:text-warning-300',
    icon: 'i-lucide-triangle-alert'
  },
  Error: {
    bg: 'bg-error/15 border-error/40',
    text: 'text-error-700 dark:text-error-300',
    icon: 'i-lucide-circle-alert'
  }
}

const rows = computed(() => announcements.value ?? [])
</script>

<template>
  <div v-if="rows.length > 0" class="flex flex-col">
    <div
      v-for="row in rows"
      :key="row.id"
      :class="['border-b px-4 py-2 flex items-center gap-3 text-sm', STYLE_BY_SEVERITY[row.severity].bg, STYLE_BY_SEVERITY[row.severity].text]"
      role="status"
    >
      <UIcon :name="STYLE_BY_SEVERITY[row.severity].icon" class="size-4 shrink-0" />
      <p class="flex-1 min-w-0">
        {{ row.message }}
      </p>
    </div>
  </div>
</template>
