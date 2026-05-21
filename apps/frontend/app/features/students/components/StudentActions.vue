<script setup lang="ts">
import type { ClassListItem, Student } from '~/features/students/domain/types'

// Write-path actions for a single student (transfer + status change), each in a
// confirm modal. Gated on students.write via AccessButton so the controls stay
// visible-but-disabled when the user lacks permission. Emits `changed` after a
// successful mutation so the detail page can refresh its data.
defineProps<{
  student: Student
  classes: ClassListItem[]
}>()

const emit = defineEmits<{ changed: [] }>()

const transferOpen = ref(false)
const statusOpen = ref(false)
const photoOpen = ref(false)
</script>

<template>
  <div class="flex items-center gap-2">
    <AccessButton
      can="students.write"
      feature="feature:students"
      icon="i-lucide-arrow-left-right"
      label="Transfer"
      color="neutral"
      variant="outline"
      @click="transferOpen = true"
    />
    <AccessButton
      can="students.write"
      feature="feature:students"
      icon="i-lucide-refresh-cw"
      label="Status"
      color="neutral"
      variant="outline"
      @click="statusOpen = true"
    />
    <AccessButton
      can="students.write"
      feature="feature:students"
      icon="i-lucide-image"
      label="Photo"
      color="neutral"
      variant="outline"
      @click="photoOpen = true"
    />

    <StudentTransferModal
      v-model:open="transferOpen"
      :student="student"
      :classes="classes"
      @saved="emit('changed')"
    />
    <StudentStatusModal
      v-model:open="statusOpen"
      :student="student"
      @saved="emit('changed')"
    />
    <StudentPhotoModal
      v-model:open="photoOpen"
      :student="student"
      @saved="emit('changed')"
    />
  </div>
</template>
