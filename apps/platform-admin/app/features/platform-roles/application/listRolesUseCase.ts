import type { PlatformRolesGateway } from '~/features/platform-roles/application/ports'
import type { RolesListResponse } from '~/features/platform-roles/domain/types'

export type ListRolesUseCase = () => Promise<RolesListResponse>

export function createListRolesUseCase(gateway: PlatformRolesGateway): ListRolesUseCase {
  return () => gateway.listRoles()
}
