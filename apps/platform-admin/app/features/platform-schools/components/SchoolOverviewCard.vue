<script setup lang="ts">
import { format, parseISO } from 'date-fns'
import type { PlatformSchool } from '~/features/platform-schools/domain/types'

defineProps<{
  school: PlatformSchool
}>()

function fullDate(iso: string): string {
  try {
    return format(parseISO(iso), 'd MMM yyyy \'at\' HH:mm')
  } catch {
    return iso
  }
}
</script>

<template>
  <UCard>
    <div class="grid grid-cols-1 sm:grid-cols-2 gap-x-6 gap-y-3">
      <div>
        <p class="text-xs uppercase text-muted">
          School ID
        </p>
        <p class="text-sm font-mono text-highlighted break-all">
          {{ school.id }}
        </p>
      </div>
      <div>
        <p class="text-xs uppercase text-muted">
          Subdomain
        </p>
        <p class="text-sm font-mono text-highlighted">
          {{ school.subdomain }}
        </p>
      </div>
      <div>
        <p class="text-xs uppercase text-muted">
          Subscription tier
        </p>
        <p class="text-sm text-highlighted">
          {{ school.tierSlug }}
        </p>
      </div>
      <div>
        <p class="text-xs uppercase text-muted">
          Status
        </p>
        <SchoolStatusBadge :status="school.status" />
      </div>
      <div class="sm:col-span-2">
        <p class="text-xs uppercase text-muted">
          Created
        </p>
        <p class="text-sm text-highlighted">
          {{ fullDate(school.createdAt) }}
        </p>
      </div>
    </div>
  </UCard>
</template>
