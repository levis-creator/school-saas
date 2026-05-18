import { describe, expect, it, vi } from 'vitest'
import { UserStatus, type Paginated, type PlatformOperator } from '~/features/platform-users/domain/types'
import type { PlatformUsersGateway } from '../ports'
import { createListPlatformUsersUseCase } from '../listPlatformUsersUseCase'

function operator(overrides: Partial<PlatformOperator> = {}): PlatformOperator {
  return {
    id: 'pu_1',
    email: 'a@b.test',
    firstName: 'A',
    lastName: 'B',
    roleSlug: 'super_admin',
    status: UserStatus.Active,
    createdAt: '2026-01-01T00:00:00Z',
    ...overrides
  }
}

function page(items: PlatformOperator[]): Paginated<PlatformOperator> {
  return { items, page: 1, pageSize: 25, total: items.length }
}

describe('listPlatformUsersUseCase', () => {
  it('forwards params and returns the paginated list', async () => {
    const gateway: PlatformUsersGateway = {
      list: vi.fn().mockResolvedValue(page([operator()])),
      create: vi.fn(),
      deactivate: vi.fn()
    }
    const list = createListPlatformUsersUseCase(gateway)

    const result = await list({ page: 2, pageSize: 50, search: 'foo' })

    expect(result.items).toHaveLength(1)
    expect(gateway.list).toHaveBeenCalledWith({ page: 2, pageSize: 50, search: 'foo' })
  })

  it('passes empty params when called with none', async () => {
    const gateway: PlatformUsersGateway = {
      list: vi.fn().mockResolvedValue(page([])),
      create: vi.fn(),
      deactivate: vi.fn()
    }
    const list = createListPlatformUsersUseCase(gateway)
    await list()
    expect(gateway.list).toHaveBeenCalledWith({})
  })

  it('propagates gateway errors', async () => {
    const gateway: PlatformUsersGateway = {
      list: vi.fn().mockRejectedValue(new Error('boom')),
      create: vi.fn(),
      deactivate: vi.fn()
    }
    const list = createListPlatformUsersUseCase(gateway)
    await expect(list()).rejects.toThrow('boom')
  })
})
