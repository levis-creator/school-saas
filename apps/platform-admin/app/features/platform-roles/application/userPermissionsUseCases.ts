import type { PlatformRolesGateway } from '~/features/platform-roles/application/ports'
import type { PlatformUserOverride, PlatformUserPermissions } from '~/features/platform-roles/domain/types'

export type GetUserPermissionsUseCase = (userId: string) => Promise<PlatformUserPermissions>
export type UpdateUserOverridesUseCase = (
  userId: string,
  overrides: PlatformUserOverride[]
) => Promise<PlatformUserPermissions>

export function createGetUserPermissionsUseCase(
  gateway: PlatformRolesGateway
): GetUserPermissionsUseCase {
  return userId => gateway.getUserPermissions(userId)
}

export function createUpdateUserOverridesUseCase(
  gateway: PlatformRolesGateway
): UpdateUserOverridesUseCase {
  return (userId, overrides) => gateway.updateUserOverrides(userId, overrides)
}
