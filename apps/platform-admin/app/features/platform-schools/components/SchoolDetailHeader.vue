<script setup lang="ts">
import type { PlatformSchool } from '~/features/platform-schools/domain/types'
import { SchoolStatus } from '~/features/platform-schools/domain/types'

defineProps<{
  school: PlatformSchool
  canWrite: boolean
  busy?: boolean
}>()

defineEmits<{
  (e: 'suspend' | 'reactivate'): void
}>()
</script>

<template>
  <div class="flex items-start justify-between gap-4 flex-wrap">
    <div class="min-w-0">
      <div class="flex items-center gap-2 flex-wrap">
        <h1 class="text-lg font-semibold text-highlighted truncate">
          {{ school.name }}
        </h1>
        <SchoolStatusBadge :status="school.status" />
      </div>
      <p class="text-sm text-muted mt-1">
        <span class="font-mono">{{ school.subdomain }}.soma.co.ke</span>
        · {{ school.tierSlug }}
      </p>
    </div>

    <div v-if="canWrite" class="flex items-center gap-2">
      <UButton
        v-if="school.status === SchoolStatus.Active"
        size="sm"
        color="error"
        variant="soft"
        icon="i-lucide-ban"
        :loading="busy"
        @click="$emit('suspend')"
      >
        Suspend
      </UButton>
      <UButton
        v-else-if="school.status === SchoolStatus.Suspended"
        size="sm"
        color="success"
        variant="soft"
        icon="i-lucide-circle-check"
        :loading="busy"
        @click="$emit('reactivate')"
      >
        Reactivate
      </UButton>
    </div>
  </div>
</template>
