import { describe, expect, it, vi } from 'vitest'
import type { PlatformSchool } from '~/features/platform-schools/domain/types'
import { SchoolStatus } from '~/features/platform-schools/domain/types'
import type { SchoolsGateway } from '../ports'
import { createGetPlatformSchoolUseCase } from '../getPlatformSchoolUseCase'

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

function gateway(overrides: Partial<SchoolsGateway> = {}): SchoolsGateway {
  return {
    list: vi.fn(),
    get: vi.fn(),
    create: vi.fn(),
    checkSubdomain: vi.fn(),
    resendInvite: vi.fn(),
    suspend: vi.fn(),
    reactivate: vi.fn(),
    ...overrides
  }
}

describe('getPlatformSchoolUseCase', () => {
  it('forwards the id to the gateway and returns the school', async () => {
    const expected = school({ id: 'sch_42' })
    const gw = gateway({ get: vi.fn().mockResolvedValue(expected) })
    const getOne = createGetPlatformSchoolUseCase(gw)

    await expect(getOne('sch_42')).resolves.toEqual(expected)
    expect(gw.get).toHaveBeenCalledWith('sch_42')
  })

  it('propagates gateway errors', async () => {
    const gw = gateway({ get: vi.fn().mockRejectedValue(new Error('not found')) })
    const getOne = createGetPlatformSchoolUseCase(gw)
    await expect(getOne('missing')).rejects.toThrow('not found')
  })
})
