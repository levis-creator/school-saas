import { describe, expect, it, vi } from 'vitest'
import { UserStatus, type PlatformOperator } from '~/features/platform-users/domain/types'
import type { CreatePlatformUserInput, PlatformUsersGateway } from '../ports'
import { createCreatePlatformUserUseCase } from '../createPlatformUserUseCase'

const input: CreatePlatformUserInput = {
  email: 'new@soma.local',
  firstName: 'New',
  lastName: 'Operator',
  roleSlug: 'support_agent',
  password: 'long-enough-pwd-1234'
}

const created: PlatformOperator = {
  id: 'pu_new',
  email: input.email,
  firstName: input.firstName,
  lastName: input.lastName,
  roleSlug: input.roleSlug,
  status: UserStatus.Active,
  createdAt: '2026-01-01T00:00:00Z'
}

describe('createPlatformUserUseCase', () => {
  it('returns the operator the gateway returns', async () => {
    const gateway: PlatformUsersGateway = {
      list: vi.fn(),
      create: vi.fn().mockResolvedValue(created),
      deactivate: vi.fn()
    }
    const create = createCreatePlatformUserUseCase(gateway)
    const result = await create(input)
    expect(result).toEqual(created)
    expect(gateway.create).toHaveBeenCalledWith(input)
  })

  it('propagates gateway errors (e.g. duplicate email)', async () => {
    const gateway: PlatformUsersGateway = {
      list: vi.fn(),
      create: vi.fn().mockRejectedValue(new Error('conflict')),
      deactivate: vi.fn()
    }
    const create = createCreatePlatformUserUseCase(gateway)
    await expect(create(input)).rejects.toThrow('conflict')
  })
})
