import type { ApiClient } from '~/core/http/types'
import type { GuardiansGateway } from '~/features/students/application/guardianPorts'
import type {
  CreateGuardianInput,
  Guardian,
  GuardianSearchItem,
  LinkGuardianInput,
  UpdateGuardianInput
} from '~/features/students/domain/guardian'

export function createHttpGuardiansGateway(api: ApiClient): GuardiansGateway {
  return {
    async listForStudent(studentId: string) {
      return await api<Guardian[]>(`/students/${studentId}/guardians`)
    },
    async create(studentId: string, input: CreateGuardianInput) {
      return await api<Guardian>(`/students/${studentId}/guardians`, { method: 'POST', body: input })
    },
    async update(studentId: string, guardianId: string, input: UpdateGuardianInput) {
      return await api<Guardian>(`/students/${studentId}/guardians/${guardianId}`, { method: 'PATCH', body: input })
    },
    async linkExisting(studentId: string, input: LinkGuardianInput) {
      return await api<Guardian>(`/students/${studentId}/guardians/link`, { method: 'POST', body: input })
    },
    async unlink(studentId: string, guardianId: string) {
      await api(`/students/${studentId}/guardians/${guardianId}`, { method: 'DELETE' })
    },
    async search(query: string) {
      return await api<GuardianSearchItem[]>('/guardians', { query: { search: query || undefined } })
    }
  }
}
