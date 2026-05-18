import { describe, expect, it, vi } from 'vitest'
import type { PlatformSchool } from '~/features/platform-schools/domain/types'
import { SchoolStatus } from '~/features/platform-schools/domain/types'
import type { SchoolsGateway } from '../ports'
import { createListSchoolsUseCase } from '../listSchoolsUseCase'

function school(overrides: Partial<PlatformSchool> = {}): PlatformSchool {
  return {
    id: 'sch_1',
    subdomain: 'kilimani',
    name: 'Kilimani Demo',
    status: SchoolStatus.Active,
    tierSlug: 'starter',
    createdAt: '2026-01-01T00:00:00Z',
    ...overrides
  }
}

describe('listSchoolsUseCase', () => {
  it('forwards params to the gateway and returns the list', async () => {
    const sample = [school(), school({ id: 'sch_2', subdomain: 'westlands' })]
    const gateway: SchoolsGateway = {
      list: vi.fn().mockResolvedValue(sample),
      get: vi.fn(),
      create: vi.fn(),
      checkSubdomain: vi.fn(),
      resendInvite: vi.fn(),
      suspend: vi.fn(),
      reactivate: vi.fn()
    }
    const listSchools = createListSchoolsUseCase(gateway)

    const result = await listSchools({ page: 1, pageSize: 5 })

    expect(result).toEqual(sample)
    expect(gateway.list).toHaveBeenCalledWith({ page: 1, pageSize: 5 })
  })

  it('defaults to no params when none provided', async () => {
    const gateway: SchoolsGateway = {
      list: vi.fn().mockResolvedValue([]),
      get: vi.fn(),
      create: vi.fn(),
      checkSubdomain: vi.fn(),
      resendInvite: vi.fn(),
      suspend: vi.fn(),
      reactivate: vi.fn()
    }
    const listSchools = createListSchoolsUseCase(gateway)
    await listSchools()
    expect(gateway.list).toHaveBeenCalledWith({})
  })

  it('propagates gateway errors', async () => {
    const gateway: SchoolsGateway = {
      list: vi.fn().mockRejectedValue(new Error('boom')),
      get: vi.fn(),
      create: vi.fn(),
      checkSubdomain: vi.fn(),
      resendInvite: vi.fn(),
      suspend: vi.fn(),
      reactivate: vi.fn()
    }
    const listSchools = createListSchoolsUseCase(gateway)
    await expect(listSchools()).rejects.toThrow('boom')
  })
})
