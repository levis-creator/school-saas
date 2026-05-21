<script setup lang="ts">
import { describeAccessDenial } from '~/core/auth/useAccess'
import { fullName } from '~/features/students/domain/types'
import type { StudentFormValues } from '~/features/students/components/StudentForm.vue'

const access = useAccess({ can: 'students.write', feature: 'feature:students' })

const route = useRoute()
const id = computed(() => String(route.params.id))

const { data: student, pending, error } = useStudent(id)
const { data: classes } = useClasses()
const { update } = useStudentMutations()
const toast = useToast()

useSeoMeta({
  title: () => student.value ? `Edit ${fullName(student.value)} — Students` : 'Edit student — Soma'
})

const notFound = computed(() => {
  const status = error.value as { statusCode?: number, status?: number } | null
  return status?.statusCode === 404 || status?.status === 404
})

const submitting = ref(false)
const errorMessage = ref<string | null>(null)

async function onSubmit(values: StudentFormValues) {
  if (!student.value) return
  submitting.value = true
  errorMessage.value = null
  try {
    // Carry the current status + concurrency token forward — the basic-fields
    // form doesn't touch status, and the backend rejects a stale xmin with 409.
    const updated = await update(student.value.id, {
      firstName: values.firstName,
      lastName: values.lastName,
      middleName: values.middleName,
      dateOfBirth: values.dateOfBirth,
      gender: values.gender,
      status: student.value.status,
      xmin: student.value.xmin
    })
    toast.add({ title: 'Changes saved', color: 'success', icon: 'i-lucide-check-circle' })
    await navigateTo(`/students/${updated.id}`)
  } catch (err: unknown) {
    // 409 detail explains a stale-write conflict ("reload before retrying").
    const data = (err as { data?: { detail?: string } })?.data
    errorMessage.value = data?.detail ?? 'Could not save changes. Please try again.'
  } finally {
    submitting.value = false
  }
}
</script>

<template>
  <UDashboardPanel id="student-edit">
    <template #header>
      <UDashboardNavbar :title="student ? `Edit ${fullName(student)}` : 'Edit student'">
        <template #leading>
          <UButton
            :to="`/students/${id}`"
            icon="i-lucide-arrow-left"
            color="neutral"
            variant="ghost"
            aria-label="Back to student"
          />
        </template>
      </UDashboardNavbar>
    </template>

    <template #body>
      <div v-if="!access.allowed" class="flex flex-col items-center gap-2 py-16 text-center">
        <UIcon name="i-lucide-lock" class="size-8 text-muted" />
        <p class="text-sm font-medium text-highlighted">
          Can't edit students
        </p>
        <p class="text-sm text-muted">
          {{ access.reason ? describeAccessDenial(access.reason) : '' }}
        </p>
      </div>

      <div v-else-if="pending && !student" class="space-y-4 max-w-xl">
        <USkeleton class="h-10 w-full" />
        <USkeleton class="h-10 w-full" />
        <USkeleton class="h-10 w-full" />
      </div>

      <div v-else-if="notFound" class="flex flex-col items-center gap-2 py-16 text-center">
        <UIcon name="i-lucide-user-x" class="size-8 text-muted" />
        <p class="text-sm font-medium text-highlighted">
          Student not found
        </p>
        <UButton
          to="/students"
          label="Back to students"
          color="neutral"
          variant="outline"
          class="mt-2"
        />
      </div>

      <UAlert
        v-else-if="error"
        color="error"
        variant="soft"
        icon="i-lucide-circle-alert"
        title="Couldn't load this student"
        :description="String((error as Error)?.message ?? error)"
      />

      <StudentForm
        v-else-if="student"
        mode="edit"
        :initial="student"
        :classes="classes ?? []"
        :submitting="submitting"
        :error-message="errorMessage"
        :cancel-to="`/students/${student.id}`"
        @submit="onSubmit"
      />
    </template>
  </UDashboardPanel>
</template>
