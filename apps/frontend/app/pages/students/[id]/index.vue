<script setup lang="ts">
import { describeAccessDenial } from '~/core/auth/useAccess'
import { fullName, genderLabel, studentPhotoSrc } from '~/features/students/domain/types'

const access = useAccess({ can: 'students.read', feature: 'feature:students' })

const route = useRoute()
const id = computed(() => String(route.params.id))

const { data: student, pending, error, refresh } = useStudent(id)
const { data: classes } = useClasses()

useSeoMeta({
  title: () => student.value ? `${fullName(student.value)} — Students` : 'Students — Soma'
})

const className = computed(() => {
  const cid = student.value?.currentClassId
  if (!cid) return null
  return classes.value?.find(c => c.id === cid)?.name ?? null
})

const dobFormatter = new Intl.DateTimeFormat('en-KE', { dateStyle: 'long' })
function formatDob(iso: string): string {
  const d = new Date(iso)
  return Number.isNaN(d.getTime()) ? iso : dobFormatter.format(d)
}

// 404 from the API surfaces as a fetch error; treat it as "not found" copy
// rather than a generic failure.
const notFound = computed(() => {
  const status = error.value as { statusCode?: number, status?: number } | null
  return status?.statusCode === 404 || status?.status === 404
})
</script>

<template>
  <UDashboardPanel id="student-detail">
    <template #header>
      <UDashboardNavbar :title="student ? fullName(student) : 'Student'">
        <template #leading>
          <UButton
            to="/students"
            icon="i-lucide-arrow-left"
            color="neutral"
            variant="ghost"
            aria-label="Back to students"
          />
        </template>
        <template #right>
          <div v-if="student" class="flex items-center gap-2">
            <AccessButton
              can="students.write"
              feature="feature:students"
              :to="`/students/${student.id}/edit`"
              icon="i-lucide-pencil"
              label="Edit"
              color="neutral"
              variant="outline"
            />
            <StudentActions
              :student="student"
              :classes="classes ?? []"
              @changed="refresh"
            />
          </div>
        </template>
      </UDashboardNavbar>
    </template>

    <template #body>
      <div v-if="!access.allowed" class="flex flex-col items-center gap-2 py-16 text-center">
        <UIcon name="i-lucide-lock" class="size-8 text-muted" />
        <p class="text-sm font-medium text-highlighted">
          Students unavailable
        </p>
        <p class="text-sm text-muted">
          {{ access.reason ? describeAccessDenial(access.reason) : '' }}
        </p>
      </div>

      <div v-else-if="pending && !student" class="space-y-4">
        <USkeleton class="h-24 w-full" />
        <USkeleton class="h-40 w-full" />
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

      <div v-else-if="student" class="flex flex-col gap-6">
        <UCard :ui="{ root: 'ring-default' }">
          <div class="flex items-center gap-4">
            <UAvatar
              :src="studentPhotoSrc(student.photoUrl)"
              :alt="fullName(student)"
              size="xl"
              icon="i-lucide-user"
            />
            <div class="min-w-0">
              <h2 class="text-lg font-semibold text-highlighted truncate">
                {{ fullName(student) }}
              </h2>
              <p class="text-sm text-muted font-mono">
                {{ student.admissionNumber }}
              </p>
            </div>
            <div class="ms-auto">
              <StudentStatusBadge :status="student.status" />
            </div>
          </div>
        </UCard>

        <UCard :ui="{ root: 'ring-default' }">
          <template #header>
            <h3 class="text-sm font-medium text-highlighted">
              Profile
            </h3>
          </template>
          <dl class="grid grid-cols-1 sm:grid-cols-2 gap-x-8 gap-y-4 text-sm">
            <div>
              <dt class="text-muted">
                Class
              </dt>
              <dd class="text-highlighted">
                {{ className ?? '—' }}
              </dd>
            </div>
            <div>
              <dt class="text-muted">
                Gender
              </dt>
              <dd class="text-highlighted">
                {{ genderLabel(student.gender) }}
              </dd>
            </div>
            <div>
              <dt class="text-muted">
                Date of birth
              </dt>
              <dd class="text-highlighted">
                {{ formatDob(student.dateOfBirth) }}
              </dd>
            </div>
            <div>
              <dt class="text-muted">
                Status
              </dt>
              <dd>
                <StudentStatusBadge :status="student.status" />
              </dd>
            </div>
          </dl>
        </UCard>

        <!-- Guardians are listed in the TODO but the backend StudentResponseDto
             does not yet expose them; deferred until a guardians field/endpoint
             exists. -->
      </div>
    </template>
  </UDashboardPanel>
</template>
