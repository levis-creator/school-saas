import type { PlatformRolesGateway } from '~/features/platform-roles/application/ports'
import type { PlatformRole } from '~/features/platform-roles/domain/types'

export type UpdateRolePermissionsUseCase = (roleId: string, permissions: string[]) => Promise<PlatformRole>

export function createUpdateRolePermissionsUseCase(
  gateway: PlatformRolesGateway
): UpdateRolePermissionsUseCase {
  return (roleId, permissions) => gateway.updateRolePermissions(roleId, permissions)
}
