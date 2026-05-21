<script setup lang="ts">
import { describeAccessDenial } from '~/core/auth/useAccess'
import type { StudentFormValues } from '~/features/students/components/StudentForm.vue'

useSeoMeta({ title: 'New student — Soma' })

// Write-path screen: gate on the write permission up-front so we don't render
// a form the user can't submit.
const access = useAccess({ can: 'students.write', feature: 'feature:students' })

const { data: classes } = useClasses()
const { create } = useStudentMutations()
const toast = useToast()

const submitting = ref(false)
const errorMessage = ref<string | null>(null)

async function onSubmit(values: StudentFormValues) {
  submitting.value = true
  errorMessage.value = null
  try {
    const created = await create({
      admissionNumber: values.admissionNumber,
      firstName: values.firstName,
      lastName: values.lastName,
      middleName: values.middleName,
      dateOfBirth: values.dateOfBirth,
      gender: values.gender,
      currentClassId: values.currentClassId
    })
    toast.add({ title: 'Student created', color: 'success', icon: 'i-lucide-check-circle' })
    await navigateTo(`/students/${created.id}`)
  } catch (err: unknown) {
    // 409 (duplicate admission no. or tier-capacity cap) carries an actionable
    // ProblemDetails.detail; 402 is handled globally by useApi (upgrade modal).
    const data = (err as { data?: { detail?: string } })?.data
    errorMessage.value = data?.detail ?? 'Could not create the student. Please try again.'
  } finally {
    submitting.value = false
  }
}
</script>

<template>
  <UDashboardPanel id="student-new">
    <template #header>
      <UDashboardNavbar title="New student">
        <template #leading>
          <UButton
            to="/students"
            icon="i-lucide-arrow-left"
            color="neutral"
            variant="ghost"
            aria-label="Back to students"
          />
        </template>
      </UDashboardNavbar>
    </template>

    <template #body>
      <div v-if="!access.allowed" class="flex flex-col items-center gap-2 py-16 text-center">
        <UIcon name="i-lucide-lock" class="size-8 text-muted" />
        <p class="text-sm font-medium text-highlighted">
          Can't add students
        </p>
        <p class="text-sm text-muted">
          {{ access.reason ? describeAccessDenial(access.reason) : '' }}
        </p>
      </div>

      <StudentForm
        v-else
        mode="create"
        :classes="classes ?? []"
        :submitting="submitting"
        :error-message="errorMessage"
        cancel-to="/students"
        @submit="onSubmit"
      />
    </template>
  </UDashboardPanel>
</template>
