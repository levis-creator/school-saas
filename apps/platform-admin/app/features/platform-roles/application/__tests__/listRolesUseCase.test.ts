import { describe, expect, it, vi } from 'vitest'
import type { PlatformRolesGateway } from '../ports'
import { createListRolesUseCase } from '../listRolesUseCase'

describe('listRolesUseCase', () => {
  it('returns whatever the gateway returns', async () => {
    const expected = {
      roles: [{
        id: 'r_1',
        slug: 'super_admin',
        name: 'Super admin',
        description: null,
        isSystem: true,
        permissions: []
      }],
      allPermissions: ['platform.schools.read']
    }
    const gateway: PlatformRolesGateway = {
      listRoles: vi.fn().mockResolvedValue(expected),
      createRole: vi.fn(),
      updateRole: vi.fn(),
      deleteRole: vi.fn(),
      updateRolePermissions: vi.fn(),
      getUserPermissions: vi.fn(),
      updateUserOverrides: vi.fn()
    }
    const list = createListRolesUseCase(gateway)
    expect(await list()).toEqual(expected)
  })
})
