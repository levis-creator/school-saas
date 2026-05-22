import type { ApiClient } from '~/core/http/types'
import type { AccountLinkGateway } from '~/features/students/application/accountLinkPorts'
import type { UserLookupItem } from '~/features/students/domain/accountLink'

interface UsersPage {
  items: Array<{ id: string, firstName: string, lastName: string, email: string, roleSlug: string }>
}

export function createHttpAccountLinkGateway(api: ApiClient): AccountLinkGateway {
  return {
    async searchUsers(query: string) {
      const page = await api<UsersPage>('/users', {
        query: { search: query || undefined, page: 1, pageSize: 20 }
      })
      return page.items.map<UserLookupItem>(u => ({
        id: u.id,
        firstName: u.firstName,
        lastName: u.lastName,
        email: u.email,
        roleSlug: u.roleSlug
      }))
    },
    async setStudentUser(studentId: string, userId: string | null) {
      await api(`/students/${studentId}/user`, { method: 'PUT', body: { userId } })
    },
    async setGuardianUser(studentId: string, guardianId: string, userId: string | null) {
      await api(`/students/${studentId}/guardians/${guardianId}/user`, { method: 'PUT', body: { userId } })
    }
  }
}
