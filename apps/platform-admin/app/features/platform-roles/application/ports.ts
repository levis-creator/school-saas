import type {
  CreatePlatformRoleInput,
  PlatformRole,
  PlatformUserOverride,
  PlatformUserPermissions,
  RolesListResponse,
  UpdatePlatformRoleInput
} from '~/features/platform-roles/domain/types'

export interface PlatformRolesGateway {
  listRoles(): Promise<RolesListResponse>
  createRole(input: CreatePlatformRoleInput): Promise<PlatformRole>
  updateRole(roleId: string, input: UpdatePlatformRoleInput): Promise<PlatformRole>
  deleteRole(roleId: string): Promise<void>
  updateRolePermissions(roleId: string, permissions: string[]): Promise<PlatformRole>
  getUserPermissions(userId: string): Promise<PlatformUserPermissions>
  updateUserOverrides(userId: string, overrides: PlatformUserOverride[]): Promise<PlatformUserPermissions>
}
