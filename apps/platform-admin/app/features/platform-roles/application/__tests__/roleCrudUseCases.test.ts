import { describe, expect, it, vi } from 'vitest'
import type { PlatformRole } from '~/features/platform-roles/domain/types'
import type { PlatformRolesGateway } from '../ports'
import {
  createCreateRoleUseCase,
  createDeleteRoleUseCase,
  createUpdateRoleUseCase
} from '../roleCrudUseCases'

const sample: PlatformRole = {
  id: 'r_1',
  slug: 'auditor',
  name: 'Auditor',
  description: 'Read-only',
  isSystem: false,
  permissions: ['platform.audit.read']
}

function emptyGateway(): PlatformRolesGateway {
  return {
    listRoles: vi.fn(),
    createRole: vi.fn(),
    updateRole: vi.fn(),
    deleteRole: vi.fn(),
    updateRolePermissions: vi.fn(),
    getUserPermissions: vi.fn(),
    updateUserOverrides: vi.fn()
  }
}

describe('createRoleUseCase', () => {
  it('forwards input to the gateway', async () => {
    const gateway = emptyGateway()
    ;(gateway.createRole as ReturnType<typeof vi.fn>).mockResolvedValue(sample)
    const create = createCreateRoleUseCase(gateway)
    const result = await create({ name: 'Auditor', description: 'Read-only', permissions: ['platform.audit.read'] })
    expect(result).toEqual(sample)
    expect(gateway.createRole).toHaveBeenCalledWith({
      name: 'Auditor',
      description: 'Read-only',
      permissions: ['platform.audit.read']
    })
  })

  it('propagates conflicts (duplicate slug, etc.)', async () => {
    const gateway = emptyGateway()
    ;(gateway.createRole as ReturnType<typeof vi.fn>).mockRejectedValue(new Error('conflict'))
    const create = createCreateRoleUseCase(gateway)
    await expect(create({ name: 'X', description: null, permissions: [] })).rejects.toThrow('conflict')
  })
})

describe('updateRoleUseCase', () => {
  it('forwards id + input to the gateway', async () => {
    const gateway = emptyGateway()
    ;(gateway.updateRole as ReturnType<typeof vi.fn>).mockResolvedValue(sample)
    const update = createUpdateRoleUseCase(gateway)
    await update('r_1', { name: 'New', description: 'Desc' })
    expect(gateway.updateRole).toHaveBeenCalledWith('r_1', { name: 'New', description: 'Desc' })
  })
})

describe('deleteRoleUseCase', () => {
  it('forwards id to the gateway', async () => {
    const gateway = emptyGateway()
    ;(gateway.deleteRole as ReturnType<typeof vi.fn>).mockResolvedValue(undefined)
    const del = createDeleteRoleUseCase(gateway)
    await del('r_1')
    expect(gateway.deleteRole).toHaveBeenCalledWith('r_1')
  })

  it('propagates 409 when role has users assigned', async () => {
    const gateway = emptyGateway()
    ;(gateway.deleteRole as ReturnType<typeof vi.fn>).mockRejectedValue(new Error('conflict'))
    const del = createDeleteRoleUseCase(gateway)
    await expect(del('r_1')).rejects.toThrow('conflict')
  })
})
