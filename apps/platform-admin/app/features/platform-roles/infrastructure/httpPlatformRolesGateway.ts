import type { ApiClient } from '~/core/http/types'
import type { PlatformRolesGateway } from '~/features/platform-roles/application/ports'
import type {
  CreatePlatformRoleInput,
  PlatformRole,
  PlatformUserOverride,
  PlatformUserPermissions,
  RolesListResponse,
  UpdatePlatformRoleInput
} from '~/features/platform-roles/domain/types'

export function createHttpPlatformRolesGateway(api: ApiClient): PlatformRolesGateway {
  return {
    async listRoles() {
      return await api<RolesListResponse>('/platform/roles')
    },
    async createRole(input: CreatePlatformRoleInput) {
      return await api<PlatformRole>('/platform/roles', {
        method: 'POST',
        body: input
      })
    },
    async updateRole(roleId: string, input: UpdatePlatformRoleInput) {
      return await api<PlatformRole>(`/platform/roles/${roleId}`, {
        method: 'PUT',
        body: input
      })
    },
    async deleteRole(roleId: string) {
      await api(`/platform/roles/${roleId}`, { method: 'DELETE' })
    },
    async updateRolePermissions(roleId: string, permissions: string[]) {
      return await api<PlatformRole>(`/platform/roles/${roleId}/permissions`, {
        method: 'PUT',
        body: { permissions }
      })
    },
    async getUserPermissions(userId: string) {
      return await api<PlatformUserPermissions>(`/platform/users/${userId}/permissions`)
    },
    async updateUserOverrides(userId: string, overrides: PlatformUserOverride[]) {
      return await api<PlatformUserPermissions>(`/platform/users/${userId}/permissions`, {
        method: 'PUT',
        body: { overrides }
      })
    }
  }
}
