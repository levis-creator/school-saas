import type { PlatformRolesGateway } from '~/features/platform-roles/application/ports'
import type {
  CreatePlatformRoleInput,
  PlatformRole,
  UpdatePlatformRoleInput
} from '~/features/platform-roles/domain/types'

export type CreateRoleUseCase = (input: CreatePlatformRoleInput) => Promise<PlatformRole>
export type UpdateRoleUseCase = (roleId: string, input: UpdatePlatformRoleInput) => Promise<PlatformRole>
export type DeleteRoleUseCase = (roleId: string) => Promise<void>

export function createCreateRoleUseCase(gateway: PlatformRolesGateway): CreateRoleUseCase {
  return input => gateway.createRole(input)
}

export function createUpdateRoleUseCase(gateway: PlatformRolesGateway): UpdateRoleUseCase {
  return (roleId, input) => gateway.updateRole(roleId, input)
}

export function createDeleteRoleUseCase(gateway: PlatformRolesGateway): DeleteRoleUseCase {
  return roleId => gateway.deleteRole(roleId)
}
