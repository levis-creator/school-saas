import type { Ref } from 'vue'
import { createHttpStudentsGateway } from '~/features/students/infrastructure/httpStudentsGateway'
import { createListStudentsUseCase } from '~/features/students/application/listStudentsUseCase'
import { createGetStudentUseCase } from '~/features/students/application/getStudentUseCase'
import { createListClassesUseCase } from '~/features/students/application/listClassesUseCase'
import type { ListStudentsParams } from '~/features/students/domain/types'

// Composition roots for the Students read-path. Each builds the gateway from
// the authed API client and wraps the relevant use-case in useAsyncData so the
// pages get { data, pending, error, refresh } for free.
//
// server: false on all three — these are authed, tenant-scoped reads behind
// the proxy; fetching client-side keeps the SSR pass from needing the session
// cookie and matches the billing/announcements composables.

export function useStudentsList(params: Ref<ListStudentsParams>) {
  const api = useApi()
  const listStudents = createListStudentsUseCase(createHttpStudentsGateway(api))
  return useAsyncData(
    'students-list',
    () => listStudents(params.value),
    { watch: [params], server: false }
  )
}

export function useStudent(id: Ref<string> | string) {
  const api = useApi()
  const getStudent = createGetStudentUseCase(createHttpStudentsGateway(api))
  const studentId = toRef(id)
  return useAsyncData(
    () => `student-${studentId.value}`,
    () => getStudent(studentId.value),
    { watch: [studentId], server: false }
  )
}

export function useClasses() {
  const api = useApi()
  const listClasses = createListClassesUseCase(createHttpStudentsGateway(api))
  return useAsyncData('students-classes', () => listClasses(), { server: false })
}
