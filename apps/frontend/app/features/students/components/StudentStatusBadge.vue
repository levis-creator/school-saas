<script setup lang="ts">
import { studentStatusColor, studentStatusLabel } from '~/features/students/domain/types'
import type { StudentStatus } from '~/features/students/domain/types'

defineProps<{ status: StudentStatus }>()
</script>

<template>
  <UBadge
    :color="studentStatusColor(status)"
    variant="subtle"
    :label="studentStatusLabel(status)"
  />
</template>
