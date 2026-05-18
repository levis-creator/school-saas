import { describe, expect, it, vi } from 'vitest'
import type { PlatformRolesGateway } from '../ports'
import {
  createGetUserPermissionsUseCase,
  createUpdateUserOverridesUseCase
} from '../userPermissionsUseCases'

const samplePerms = {
  userId: 'u_1',
  roleSlug: 'support_agent',
  rolePermissions: ['platform.audit.read'],
  overrides: [{ permissionCode: 'platform.schools.read', isGrant: true }],
  effectivePermissions: ['platform.audit.read', 'platform.schools.read']
}

describe('userPermissionsUseCases', () => {
  it('getUserPermissions delegates to gateway with the id', async () => {
    const gateway: PlatformRolesGateway = {
      listRoles: vi.fn(),
      createRole: vi.fn(),
      updateRole: vi.fn(),
      deleteRole: vi.fn(),
      updateRolePermissions: vi.fn(),
      getUserPermissions: vi.fn().mockResolvedValue(samplePerms),
      updateUserOverrides: vi.fn()
    }
    const get = createGetUserPermissionsUseCase(gateway)
    expect(await get('u_1')).toEqual(samplePerms)
    expect(gateway.getUserPermissions).toHaveBeenCalledWith('u_1')
  })

  it('updateUserOverrides forwards the override list', async () => {
    const gateway: PlatformRolesGateway = {
      listRoles: vi.fn(),
      createRole: vi.fn(),
      updateRole: vi.fn(),
      deleteRole: vi.fn(),
      updateRolePermissions: vi.fn(),
      getUserPermissions: vi.fn(),
      updateUserOverrides: vi.fn().mockResolvedValue(samplePerms)
    }
    const update = createUpdateUserOverridesUseCase(gateway)
    const overrides = [
      { permissionCode: 'platform.schools.read', isGrant: true },
      { permissionCode: 'platform.audit.read', isGrant: false }
    ]
    expect(await update('u_1', overrides)).toEqual(samplePerms)
    expect(gateway.updateUserOverrides).toHaveBeenCalledWith('u_1', overrides)
  })
})
