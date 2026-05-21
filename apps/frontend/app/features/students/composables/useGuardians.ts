import type { Ref } from 'vue'
import { createHttpGuardiansGateway } from '~/features/students/infrastructure/httpGuardiansGateway'

// Read-path for a student's guardians. server: false to match the other
// tenant-scoped reads (authed, behind the proxy). Keyed by student id and
// re-fetches when it changes.
export function useGuardians(studentId: Ref<string> | string) {
  const gateway = createHttpGuardiansGateway(useApi())
  const id = toRef(studentId)
  return useAsyncData(
    () => `student-guardians-${id.value}`,
    () => gateway.listForStudent(id.value),
    { watch: [id], server: false }
  )
}
